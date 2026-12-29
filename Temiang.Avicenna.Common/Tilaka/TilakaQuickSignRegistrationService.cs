using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaQuickSignRegistrationService
    {
        private readonly ITilakaQuickSignRegistrationStore _store;
        private readonly Service _service;
        private readonly string _userId;

        public TilakaQuickSignRegistrationService(
            ITilakaQuickSignRegistrationStore store,
            Service service,
            string userId)
        {
            _store = store;
            _service = service;
            _userId = userId;
        }

        public TilakaQuickSignRegistrationResult Register(int max)
        {
            if (max <= 0 || max > 50) max = 10;

            var result = new TilakaQuickSignRegistrationResult();

            foreach (var candidate in _store.FindQuickSignCandidates(max))
            {
                result.Checked++;

                try
                {
                    if (string.IsNullOrWhiteSpace(candidate.Email))
                    {
                        MarkFailed(candidate, "Email dokter belum diisi.", result);
                        continue;
                    }

                    var response = _service.AddQuickSignUsers(new[] { candidate.Email });
                    string error;
                    var success = IsSuccess(response, out error);

                    if (success)
                    {
                        _store.UpdateQuickSignUser(
                            TilakaConstant.RelatedType.Paramedic,
                            candidate.ParamedicID,
                            true, DateTime.Now, null, _userId);
                        result.Registered++;
                    }
                    else
                    {
                        MarkFailed(candidate, error, result);
                    }
                }
                catch (Exception ex)
                {
                    MarkFailed(candidate, ex.Message, result);
                }
            }

            return result;
        }

        private void MarkFailed(TilakaQuickSignCandidate candidate, string error,
            TilakaQuickSignRegistrationResult result)
        {
            var message = Truncate(error, 500);
            _store.UpdateQuickSignUser(
                TilakaConstant.RelatedType.Paramedic,
                candidate.ParamedicID,
                false, null, message, _userId);

            result.Failed++;
            result.Messages.Add(Truncate(
                candidate.ParamedicID + ": " + message, 1000));
        }

        private static bool IsSuccess(QuickSignAddUsersResponse response, out string error)
        {
            error = null;

            if (response == null)
            {
                error = "Respons Tilaka kosong.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(response.TechnicalError))
            {
                error = response.TechnicalError;
                return false;
            }

            if (response.Data != null)
            {
                foreach (var item in response.Data)
                {
                    if (string.Equals(item.Status, "success",
                            StringComparison.OrdinalIgnoreCase)
                        || (!string.IsNullOrEmpty(item.Error)
                            && item.Error.IndexOf("already registered",
                                StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        return true;
                    }

                    if (!string.IsNullOrEmpty(item.Error))
                        error = item.Error;
                }
            }

            if (string.IsNullOrWhiteSpace(error))
                error = response.Message;

            if (string.IsNullOrWhiteSpace(error))
                error = "Gagal mendaftarkan Quick Sign user.";

            return false;
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
            return value.Substring(0, maxLength);
        }
    }
}
