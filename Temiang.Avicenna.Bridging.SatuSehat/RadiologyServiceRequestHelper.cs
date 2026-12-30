using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Temiang.Avicenna.BusinessObject;

namespace Temiang.Avicenna.Bridging.SatuSehat
{
    public sealed class RadiologyServiceRequestResult
    {
        private const string FailureMessage = "Radiology ServiceRequest was not confirmed. Check the SatuSehat result log before retrying.";

        public bool IsSuccess { get; private set; }
        public string Message { get; private set; }

        public static RadiologyServiceRequestResult Failed(string message)
        {
            return new RadiologyServiceRequestResult { Message = GetFailureMessage(message) };
        }

        private static string GetFailureMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return FailureMessage;
            // Extract the error description without displaying the complete response body.
            if (!message.TrimStart().StartsWith("{") && !message.TrimStart().StartsWith("[")) return message;
            try
            {
                var response = JObject.Parse(message);
                var issues = response["issue"] as JArray;
                if (issues != null)
                {
                    var descriptions = issues.OfType<JObject>()
                        .Select(issue => (string)issue["details"]?["text"])
                        .Where(text => !string.IsNullOrWhiteSpace(text));
                    var description = string.Join(" ", descriptions);
                    if (!string.IsNullOrWhiteSpace(description)) return description;
                }
            }
            catch (Newtonsoft.Json.JsonException)
            {
                // Keep malformed or unrecognized response bodies out of the page.
            }
            return FailureMessage;
        }

        public static RadiologyServiceRequestResult FromResponse(string response)
        {
            if (string.IsNullOrWhiteSpace(response)) return Failed(FailureMessage);
            try
            {
                var result = JObject.Parse(response);
                var issue = result["issue"] as JObject;
                if ((string)issue?["severity"] == "success")
                    return new RadiologyServiceRequestResult { IsSuccess = true, Message = string.Empty };

                return Failed((string)issue?["text"]);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return Failed(FailureMessage);
            }
        }
    }

    public class RadiologyServiceRequestException : Exception
    {
        public RadiologyServiceRequestException(string message) : base(message) { }
    }

    public static class RadiologyServiceRequestHelper
    {
        public const string MissingInpatientEncounterMessage = "EncounterID rawat inap belum tersimpan setelah proses admission. Periksa log SATUSEHAT task 02.1, lalu kirim ulang ServiceRequest.";

        public static bool IsInpatientAdmission(JObject resource)
        {
            return (string)resource["resourceType"] == "Encounter"
                && (string)resource["class"]?["code"] == "IMP"
                && (string)resource["status"] == "in-progress";
        }

        public static bool HasEncounterIdentifier(JObject resource, string organizationId, string registrationNo)
        {
            var identifiers = resource["identifier"] as JArray;
            return identifiers != null && identifiers.Any(identifier =>
                (string)identifier["system"] == "http://sys-ids.kemkes.go.id/encounter/" + organizationId
                && (string)identifier["value"] == registrationNo);
        }

        public static JObject FindRemoteInpatientEncounter(JObject bundle, JObject expected, string organizationId, string registrationNo)
        {
            if ((string)bundle["resourceType"] != "Bundle" || (string)bundle["type"] != "searchset")
                throw new RadiologyServiceRequestException("Unexpected inpatient encounter search response; sending was stopped.");
            var entries = bundle["entry"] as JArray;
            if (entries == null || entries.Count == 0)
            {
                if ((int?)bundle["total"] > 0)
                    throw new RadiologyServiceRequestException("Incomplete inpatient encounter search response; sending was stopped.");
                return null;
            }
            var matches = entries.Select(entry => entry["resource"] as JObject).Where(resource => resource != null
                && (string)resource["resourceType"] == "Encounter"
                && HasEncounterIdentifier(resource, organizationId, registrationNo)).ToList();
            if (matches.Count == 0) return null;
            if (matches.Count > 1)
                throw new RadiologyServiceRequestException("Multiple inpatient encounters found for this registration. Reconcile the results before retrying.");
            var resourceMatch = matches[0];
            Guid encounterId;
            if (!IsInpatientAdmission(resourceMatch)
                || !Guid.TryParse((string)resourceMatch["id"], out encounterId) || encounterId == Guid.Empty
                || string.IsNullOrWhiteSpace((string)expected["subject"]?["reference"])
                || (string)resourceMatch["subject"]?["reference"] != (string)expected["subject"]?["reference"])
                throw new RadiologyServiceRequestException("Existing encounter does not match this inpatient admission or is no longer in progress.");
            return resourceMatch;
        }

        public static string InpatientEncounterError(SatuSehatKunjungan encounter)
        {
            if (encounter != null && encounter.IsClosed == true)
                return "SatuSehat data for this registration is closed";
            if (encounter == null || !encounter.EncounterID.HasValue || encounter.EncounterID.Value == Guid.Empty)
                return MissingInpatientEncounterMessage;
            return string.Empty;
        }
        private static readonly object[] RegistrationLocks = Enumerable.Range(0, 64).Select(i => new object()).ToArray();

        public static object RegistrationLock(string registrationNo)
        {
            return RegistrationLocks[(registrationNo.GetHashCode() & int.MaxValue) % RegistrationLocks.Length];
        }

        // The ILP template uses the order number as its identifier and order-sequence
        // as its accession number. Match the latter so multiple items stay distinct.
        public static SatuSehatResult FindOrder(JObject resource, IEnumerable<SatuSehatResult> orders)
        {
            var identifiers = resource["identifier"] as JArray;
            if (identifiers == null) return null;
            var values = identifiers.Select(i => (string)i["value"]).ToList();
            var matches = orders.Where(o => values.Contains(o.Category + "-" + o.Code)).ToList();
            if (matches.Count > 1)
                throw new InvalidOperationException("Radiology ServiceRequest identifiers match multiple order items.");
            return matches.SingleOrDefault();
        }

        public static string ResponseId(JToken entry)
        {
            var status = (string)entry["response"]?["status"];
            if (!string.IsNullOrEmpty(status) && !status.StartsWith("2")) return null;
            var resourceType = (string)entry["resource"]?["resourceType"];
            if (!string.IsNullOrEmpty(resourceType) && resourceType != "ServiceRequest") return null;
            var id = (string)entry["resource"]?["id"];
            Guid parsed;
            if (Guid.TryParse(id, out parsed)) return parsed.ToString();
            var location = (string)entry["response"]?["location"];
            if (string.IsNullOrWhiteSpace(location)) return null;
            var parts = location.Split('/');
            for (var i = 0; i + 1 < parts.Length; i++)
                if (parts[i] == "ServiceRequest" && Guid.TryParse(parts[i + 1], out parsed))
                    return parsed.ToString();
            return null;
        }

        public static JObject FindRemoteResource(JObject bundle, string encounterId, string transactionNo, string sequenceNo)
        {
            if ((string)bundle["resourceType"] != "Bundle" || (string)bundle["type"] != "searchset")
                throw new RadiologyServiceRequestException("Unexpected ServiceRequest search response; sending was stopped.");
            var entries = bundle["entry"] as JArray;
            if (entries == null || entries.Count == 0)
            {
                if ((int?)bundle["total"] > 0)
                    throw new RadiologyServiceRequestException("Incomplete ServiceRequest search response; sending was stopped.");
                return null;
            }
            var order = new SatuSehatResult { Category = transactionNo, Code = sequenceNo };
            var matches = entries.Select(e => e["resource"] as JObject).Where(r => r != null
                && (string)r["resourceType"] == "ServiceRequest" && FindOrder(r, new[] { order }) != null).ToList();
            if (matches.Count == 0) return null;
            if (matches.Count > 1)
                throw new RadiologyServiceRequestException("Multiple ServiceRequests found for this order item. Reconcile the remote results before retrying.");
            if (!string.Equals((string)matches[0]["encounter"]?["reference"],
                "Encounter/" + encounterId, StringComparison.OrdinalIgnoreCase))
                throw new RadiologyServiceRequestException("ServiceRequest search did not match the encounter and order item; sending was stopped.");
            Guid id;
            if (!Guid.TryParse((string)matches[0]["id"], out id))
                throw new RadiologyServiceRequestException("ServiceRequest search response has no valid resource ID.");
            return matches[0];
        }

        public static void ReuseResource(JObject entry, Guid resourceId)
        {
            var resource = (JObject)entry["resource"];
            resource["id"] = resourceId.ToString();
            entry["request"] = new JObject
            {
                ["method"] = "PUT",
                ["url"] = "ServiceRequest/" + resourceId
            };
            // Keep fullUrl: other entries in this transaction may reference its urn.
        }
    }
}
