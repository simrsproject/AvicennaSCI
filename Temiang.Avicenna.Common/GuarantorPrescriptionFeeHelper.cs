using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Temiang.Avicenna.BusinessObject;

namespace Temiang.Avicenna.Common
{
    public static class GuarantorPrescriptionFeeHelper
    {
        // Cache only within one request so master changes apply on the next request.
        public static GuarantorPrescriptionFeeRule GetRule(string guarantorID)
        {
            if (string.IsNullOrEmpty(guarantorID)) return null;
            var context = HttpContext.Current;
            var key = "GuarantorPrescriptionFee:" + guarantorID;
            if (context != null && context.Items.Contains(key))
                return context.Items[key] as GuarantorPrescriptionFeeRule;
            var rule = GuarantorPrescriptionFee.Load(guarantorID);
            if (context != null) context.Items[key] = rule;
            return rule;
        }

        public static decimal GetMasterAmount(string embalaceID)
        {
            if (string.IsNullOrEmpty(embalaceID)) return 0m;
            var context = HttpContext.Current;
            var key = "GuarantorPrescriptionFee:Master:" + embalaceID;
            if (context != null && context.Items.Contains(key)) return (decimal)context.Items[key];
            var master = new Embalace();
            var amount = master.LoadByPrimaryKey(embalaceID) ? master.EmbalaceFeeAmount ?? 0m : 0m;
            if (context != null) context.Items[key] = amount;
            return amount;
        }

        public static bool Apply(string guarantorID, TransPrescriptionItem item, DateTime prescriptionDate)
        {
            var rule = GetRule(guarantorID);
            if (rule == null || item.es.IsDeleted || item.es.RowState == System.Data.DataRowState.Detached
                || (item.IsVoid ?? false) || !rule.Applies(item.IsCompound ?? false, prescriptionDate)) return false;
            var masterAmount = (item.IsCompound ?? false) && string.IsNullOrEmpty(item.ParentNo) && (item.ResultQty ?? 0) > 0
                ? GetMasterAmount(item.EmbalaceID) : 0m;
            if (!rule.Apply(item, prescriptionDate, masterAmount)) return false;
            UpdateAmounts(item);
            return true;
        }

        public static void ApplyAll(string guarantorID, IEnumerable<TransPrescriptionItem> prescriptionItems,
            DateTime prescriptionDate, bool isReturn)
        {
            if (isReturn) return; // Returns use the original transaction's fee allocation.
            var rule = GetRule(guarantorID);
            if (rule == null || !rule.IsActive) return;
            var items = prescriptionItems.Where(x => !x.es.IsDeleted && x.es.RowState != System.Data.DataRowState.Detached).ToList();
            foreach (var item in items)
                Apply(guarantorID, item, prescriptionDate);
        }

        private static void UpdateAmounts(TransPrescriptionItem item)
        {
            var gross = (item.ResultQty ?? 0) * (item.Price ?? 0) + (item.RecipeAmount ?? 0)
                + (item.EmbalaceAmount ?? 0) + (item.SweetenerAmount ?? 0);
            var discount = item.DiscountAmount ?? 0;
            item.Total = gross - discount;
            item.LineAmount = AppSession.Parameter.IsPrescriptionDiscountAfterRounding
                ? Helper.Rounding(gross, AppEnum.RoundingType.Prescription) - discount
                : Helper.Rounding(gross - discount, AppEnum.RoundingType.Prescription);
        }
    }
}
