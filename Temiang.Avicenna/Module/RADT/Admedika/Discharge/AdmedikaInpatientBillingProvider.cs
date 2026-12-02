using System;
using System.Data;
using System.Linq;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;

namespace Temiang.Avicenna.Module.RADT.Admedika
{
    internal static class AdmedikaInpatientBillingProvider
    {
        public static DataTable Load(string registrationNo)
        {
            var registrations = Helper.MergeBilling.GetMergeRegistration(registrationNo)
                .Concat(new[] { registrationNo }).Distinct().ToArray();
            var charges = new TransChargesItemQuery("a");
            var header = new TransChargesQuery("c");
            var item = new ItemQuery("b");
            charges.InnerJoin(header).On(charges.TransactionNo == header.TransactionNo);
            charges.InnerJoin(item).On(charges.ItemID == item.ItemID);
            charges.Select(charges.TransactionNo, charges.SequenceNo, charges.ItemID, item.ItemName,
                item.ItemGroupID.As("GroupCode"), charges.ChargeQuantity.As("Quantity"), charges.Price.As("UnitPrice"),
                header.TransactionDate.As("IssueDate"),
                "<CASE WHEN c.IsCorrection = 1 THEN -ABS(a.ChargeQuantity * a.Price + a.CitoAmount) ELSE a.ChargeQuantity * a.Price + a.CitoAmount END AS GrossAmount>",
                "<CASE WHEN c.IsCorrection = 1 THEN -ABS(a.DiscountAmount) ELSE a.DiscountAmount END AS DiscountAmount>");
            charges.Where(header.RegistrationNo.In(registrations), header.IsVoid == false,
                charges.IsVoid == false, header.IsApproved == true, charges.IsApprove == true,
                charges.Or(charges.IsBillProceed == true, header.IsBillProceed == true),
                charges.Or(charges.ParentNo == string.Empty, charges.ParentNo.IsNull()),
                charges.Or(header.PackageReferenceNo == string.Empty, header.PackageReferenceNo.IsNull()));
            var table = charges.LoadDataTable();
            table.Columns.Add("SourceType", typeof(string));
            foreach (DataRow row in table.Rows) row["SourceType"] = "CHARGE";

            var prescription = new TransPrescriptionItemQuery("a");
            var prescriptionHeader = new TransPrescriptionQuery("c");
            var drug = new ItemQuery("b");
            prescription.InnerJoin(prescriptionHeader).On(prescription.PrescriptionNo == prescriptionHeader.PrescriptionNo);
            prescription.InnerJoin(drug).On(prescription.ItemID == drug.ItemID);
            prescription.Select(prescription.PrescriptionNo.As("TransactionNo"), prescription.SequenceNo,
                "<CASE WHEN ISNULL(a.ItemInterventionID, '') = '' THEN a.ItemID ELSE a.ItemInterventionID END AS ItemID>",
                "<ISNULL((SELECT TOP 1 ItemName FROM Item WHERE ItemID = NULLIF(a.ItemInterventionID, '')), b.ItemName) AS ItemName>",
                drug.ItemGroupID.As("GroupCode"), prescription.ResultQty.As("Quantity"), prescription.Price.As("UnitPrice"),
                prescriptionHeader.PrescriptionDate.As("IssueDate"),
                "<a.LineAmount + ISNULL(a.DiscountAmount, 0) AS GrossAmount>", prescription.DiscountAmount);
            prescription.Where(prescriptionHeader.RegistrationNo.In(registrations), prescriptionHeader.IsVoid == false,
                prescription.IsVoid == false, prescriptionHeader.IsApproval == true, prescription.IsApprove == true,
                prescription.Or(prescription.IsBillProceed == true, prescriptionHeader.IsBillProceed == true));
            foreach (DataRow source in prescription.LoadDataTable().Rows)
            {
                var row = table.NewRow();
                foreach (DataColumn column in source.Table.Columns) row[column.ColumnName] = source[column];
                row["SourceType"] = "PRESCRIPTION";
                table.Rows.Add(row);
            }
            table.Columns.Add("GroupName", typeof(string));
            table.Columns.Add("NetAmount", typeof(decimal));
            foreach (DataRow row in table.Rows)
            {
                var group = new ItemGroup();
                if (group.LoadByPrimaryKey(Convert.ToString(row["GroupCode"])))
                    row["GroupName"] = group.ItemGroupName;
                row["NetAmount"] = Amount(row, "GrossAmount") - Amount(row, "DiscountAmount");
            }
            table.DefaultView.Sort = "GroupCode, IssueDate, SourceType, TransactionNo, SequenceNo";
            return table.DefaultView.ToTable();
        }

        internal static decimal Amount(DataRow row, string column)
        {
            return row.IsNull(column) ? 0 : Convert.ToDecimal(row[column]);
        }
    }
}
