using System;
using System.Data;
using Temiang.Dal.Core;
using Temiang.Dal.Interfaces;
using Temiang.Dal.DynamicQuery;
using Temiang.Avicenna.Common;
using Temiang.Avicenna.Common.Admedika;

namespace Temiang.Avicenna.Module.RADT.Admedika
{
    internal static class AdmedikaInpatientSubmissionStore
    {
        private static esParameters Parameters(long claimId)
        {
            var parameters = new esParameters();
            parameters.Add("ClaimId", claimId, esParameterDirection.Input, DbType.Int64, 0);
            return parameters;
        }

        public static DataTable History(long claimId)
        {
            return new esUtility().FillDataTable(esQueryType.Text,
                "SELECT TOP 100 AdmedikaInpatientSubmissionID, ServiceID, FinalFlag, SubmissionStatus, " +
                "ReferenceID, CreatedDateTime, CreatedByUserID, CompletedDateTime, FormFUrl " +
                "FROM dbo.AdmedikaInpatientSubmission WHERE AdmedikaClaimTransactionID=@ClaimId " +
                "ORDER BY AdmedikaInpatientSubmissionID DESC", Parameters(claimId));
        }

        public static string BillRequest(long claimId, long submissionId)
        {
            var parameters = Parameters(claimId);
            parameters.Add("Id", submissionId, esParameterDirection.Input, DbType.Int64, 0);
            return Convert.ToString(new esUtility().ExecuteScalar(esQueryType.Text,
                "SELECT RequestJson FROM dbo.AdmedikaInpatientSubmission WHERE AdmedikaClaimTransactionID=@ClaimId " +
                "AND AdmedikaInpatientSubmissionID=@Id AND ServiceID='FINAL_BILL'", parameters));
        }

        public static long LatestBillId(long claimId)
        {
            var value = new esUtility().ExecuteScalar(esQueryType.Text,
                "SELECT TOP 1 AdmedikaInpatientSubmissionID FROM dbo.AdmedikaInpatientSubmission " +
                "WHERE AdmedikaClaimTransactionID=@ClaimId AND ServiceID='FINAL_BILL' AND SubmissionStatus='Succeeded' " +
                "ORDER BY AdmedikaInpatientSubmissionID DESC", Parameters(claimId));
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt64(value);
        }

        public static bool HasSuccessfulBill(long claimId, string flag)
        {
            var parameters = Parameters(claimId);
            parameters.Add("Flag", flag, esParameterDirection.Input, DbType.String, 1);
            return Convert.ToInt32(new esUtility().ExecuteScalar(esQueryType.Text,
                "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.AdmedikaInpatientSubmission " +
                "WHERE AdmedikaClaimTransactionID=@ClaimId AND ServiceID='FINAL_BILL' " +
                "AND FinalFlag=@Flag AND SubmissionStatus='Succeeded') THEN 1 ELSE 0 END", parameters)) == 1;
        }

        public static long Begin(long claimId, string serviceId, string flag, string requestJson)
        {
            var parameters = Parameters(claimId);
            parameters.Add("ServiceId", serviceId, esParameterDirection.Input, DbType.String, 40);
            parameters.Add("Flag", flag ?? string.Empty, esParameterDirection.Input, DbType.String, 1);
            parameters.Add("Request", requestJson, esParameterDirection.Input, DbType.String, -1);
            parameters.Add("UserId", AppSession.UserLogin.UserID, esParameterDirection.Input, DbType.String, 40);
            return Convert.ToInt64(new esUtility().ExecuteScalar(esQueryType.Text, @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM dbo.AdmedikaInpatientSubmission WITH (UPDLOCK, HOLDLOCK)
    WHERE AdmedikaClaimTransactionID=@ClaimId AND
        (SubmissionStatus='Sending' OR (@ServiceId='FINAL_BILL' AND SubmissionStatus='Unknown'
            AND ServiceID IN ('FINAL_BILL','DISCHARGE_IP')) OR
         (@ServiceId='FINAL_BILL' AND ServiceID='FINAL_BILL' AND FinalFlag='Y' AND SubmissionStatus='Succeeded')))
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR('A submission is in progress, its outcome is unknown, or the final bill has already been accepted. Check submission history and claim status.',16,1);
    RETURN;
END;
IF @ServiceId='FINAL_BILL' AND @Flag='Y' AND NOT EXISTS
    (SELECT 1 FROM dbo.AdmedikaInpatientSubmission WITH (UPDLOCK, HOLDLOCK)
     WHERE AdmedikaClaimTransactionID=@ClaimId AND ServiceID='FINAL_BILL'
         AND FinalFlag='N' AND SubmissionStatus='Succeeded')
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR('Send an interim bill successfully before sending the final bill.',16,1);
    RETURN;
END;
INSERT dbo.AdmedikaInpatientSubmission
    (AdmedikaClaimTransactionID,ServiceID,FinalFlag,SubmissionStatus,RequestJson,CreatedDateTime,CreatedByUserID)
VALUES (@ClaimId,@ServiceId,@Flag,'Sending',@Request,GETDATE(),@UserId);
DECLARE @Id BIGINT=CONVERT(BIGINT,SCOPE_IDENTITY());
COMMIT TRANSACTION;
SELECT @Id;", parameters));
        }

        public static void RecordAssessment(long claimId, string requestJson, AdmedikaResponse response,
            string status, string formFUrl)
        {
            var parameters = Parameters(claimId);
            parameters.Add("Request", requestJson, esParameterDirection.Input, DbType.String, -1);
            parameters.Add("Response", response.RawResponse ?? response.TechnicalError ?? string.Empty,
                esParameterDirection.Input, DbType.String, -1);
            parameters.Add("Reference", response.ReferenceID ?? string.Empty, esParameterDirection.Input, DbType.String, 30);
            parameters.Add("Status", status, esParameterDirection.Input, DbType.String, 20);
            parameters.Add("Url", formFUrl ?? string.Empty, esParameterDirection.Input, DbType.String, -1);
            parameters.Add("User", AppSession.UserLogin.UserID, esParameterDirection.Input, DbType.String, 40);
            new esUtility().ExecuteNonQuery(esQueryType.Text, @"
INSERT dbo.AdmedikaInpatientSubmission
    (AdmedikaClaimTransactionID,ServiceID,SubmissionStatus,RequestJson,ResponseJson,ReferenceID,FormFUrl,
     CreatedDateTime,CompletedDateTime,CreatedByUserID)
VALUES (@ClaimId,'PRE_ASSESSMENT_STATUS',@Status,@Request,@Response,@Reference,@Url,GETDATE(),GETDATE(),@User);",
                parameters);
        }

        public static void Complete(long id, AdmedikaResponse response, string status, string formFUrl)
        {
            var parameters = new esParameters();
            parameters.Add("Id", id, esParameterDirection.Input, DbType.Int64, 0);
            parameters.Add("Status", status, esParameterDirection.Input, DbType.String, 20);
            parameters.Add("Response", response.RawResponse ?? response.TechnicalError ?? string.Empty,
                esParameterDirection.Input, DbType.String, -1);
            parameters.Add("Reference", response.ReferenceID ?? string.Empty, esParameterDirection.Input, DbType.String, 30);
            parameters.Add("Url", formFUrl ?? string.Empty, esParameterDirection.Input, DbType.String, -1);
            new esUtility().ExecuteNonQuery(esQueryType.Text,
                "UPDATE dbo.AdmedikaInpatientSubmission SET SubmissionStatus=@Status, ResponseJson=@Response, " +
                "ReferenceID=@Reference, FormFUrl=@Url, CompletedDateTime=GETDATE() WHERE AdmedikaInpatientSubmissionID=@Id", parameters);
        }
    }
}
