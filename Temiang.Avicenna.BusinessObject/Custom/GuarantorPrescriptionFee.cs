using System;
using System.Data;
using Temiang.Dal.Core;
using Temiang.Dal.DynamicQuery;
using Temiang.Dal.Interfaces;

namespace Temiang.Avicenna.BusinessObject
{
    // Per-guarantor amounts by prescription type. No item/FOI list is used.
    [Serializable]
    public sealed class GuarantorPrescriptionFeeRule
    {
        public bool IsActive { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public decimal NonCompoundAmount { get; set; }
        public bool IsCompoundEnabled { get; set; }
        public decimal CompoundAmount { get; set; }
        public byte[] Version { get; set; }

        public GuarantorPrescriptionFeeRule()
        {
            EffectiveFrom = DateTime.Today;
        }

        public bool Applies(bool isCompound, DateTime prescriptionDate)
        {
            return IsActive && (!isCompound || IsCompoundEnabled)
                && prescriptionDate.Date >= EffectiveFrom.Date;
        }

        public decimal AmountFor(decimal quantity)
        {
            return quantity > 0 ? NonCompoundAmount : 0m;
        }

        // masterEmbalaceAmount must come from the selected packaging master,
        // never from item.EmbalaceAmount (which may already include the surcharge).
        public bool Apply(TransPrescriptionItem item, DateTime prescriptionDate, decimal masterEmbalaceAmount = 0m)
        {
            if (item.es.IsDeleted || item.es.RowState == DataRowState.Detached || (item.IsVoid ?? false)
                || !Applies(item.IsCompound ?? false, prescriptionDate)) return false;
            if (item.IsCompound ?? false)
            {
                item.EmbalaceAmount = string.IsNullOrEmpty(item.ParentNo) && (item.ResultQty ?? 0) > 0
                    ? masterEmbalaceAmount + CompoundAmount : 0m;
                // Keep the selected packaging ID; do not substitute the non-compound ID.
                return true;
            }
            // Non-compound fees are monetary amounts, not a choice of packaging.
            // Keep the existing empty packaging ID instead of labelling every drug as a bottle/capsule.
            item.EmbalaceAmount = AmountFor(item.ResultQty ?? 0);
            item.EmbalaceID = string.Empty;
            return true;
        }
    }

    public static class GuarantorPrescriptionFee
    {
        public static bool IsInstalled()
        {
            return Convert.ToInt32(new esUtility().ExecuteScalar(esQueryType.Text,
                "SELECT CASE WHEN OBJECT_ID('dbo.GuarantorPrescriptionFeeRule','U') IS NOT NULL " +
                "AND OBJECT_ID('dbo.GuarantorPrescriptionFeeRule_Save','P') IS NOT NULL THEN 1 ELSE 0 END")) == 1;
        }

        public static GuarantorPrescriptionFeeRule Load(string guarantorID)
        {
            if (string.IsNullOrEmpty(guarantorID) || !IsInstalled()) return null;
            var parameters = new esParameters();
            parameters.Add("GuarantorID", guarantorID);
            var data = new esUtility().FillDataTable(esQueryType.Text, @"
SELECT r.IsActive, r.EffectiveFrom, r.NonCompoundAmount, r.IsCompoundEnabled, r.CompoundAmount,
       r.Version
FROM dbo.GuarantorPrescriptionFeeRule r
WHERE r.GuarantorID = @GuarantorID", parameters);
            if (data.Rows.Count == 0) return null;
            var row = data.Rows[0];
            var rule = new GuarantorPrescriptionFeeRule
            {
                IsActive = Convert.ToBoolean(row["IsActive"]),
                EffectiveFrom = Convert.ToDateTime(row["EffectiveFrom"]),
                NonCompoundAmount = Convert.ToDecimal(row["NonCompoundAmount"]),
                IsCompoundEnabled = Convert.ToBoolean(row["IsCompoundEnabled"]),
                CompoundAmount = Convert.ToDecimal(row["CompoundAmount"]),
                Version = (byte[])row["Version"]
            };
            return rule;
        }

        public static void Save(string guarantorID, GuarantorPrescriptionFeeRule rule, string userID)
        {
            if (rule.NonCompoundAmount < 0 || rule.NonCompoundAmount > 999999999999.99m)
                throw new ArgumentOutOfRangeException("rule", "Invalid non-compound fee.");
            if (rule.CompoundAmount < 0 || rule.CompoundAmount > 999999999999.99m)
                throw new ArgumentOutOfRangeException("rule", "Invalid compound fee.");
            var parameters = CreateSaveParameters(guarantorID, rule, userID);
            using (var transaction = new esTransactionScope())
            {
                // DAL quotes schema and procedure separately; do not include "dbo." in the procedure name.
                var utility = new esUtility();
                utility.ExecuteNonQuery("dbo", "GuarantorPrescriptionFeeRule_Save", parameters);
                transaction.Complete();
            }
        }

        private static esParameters CreateSaveParameters(string guarantorID, GuarantorPrescriptionFeeRule rule, string userID)
        {
            var parameters = new esParameters();
            parameters.Add("GuarantorID", guarantorID);
            parameters.Add("IsActive", rule.IsActive);
            parameters.Add("EffectiveFrom", rule.EffectiveFrom.Date);
            parameters.Add("Amount", rule.NonCompoundAmount);
            parameters.Add("IsCompoundEnabled", rule.IsCompoundEnabled);
            parameters.Add("CompoundAmount", rule.CompoundAmount);
            parameters.Add("UserID", userID);
            // This DAL infers input SQL types from values, even when DbType is supplied.
            // A typed binary NULL prevents DBNull.Value from becoming an nvarchar parameter.
            parameters.Add("Version", rule.Version == null ? (object)System.Data.SqlTypes.SqlBinary.Null : rule.Version,
                esParameterDirection.Input, DbType.Binary, 8);
            return parameters;
        }
    }
}
