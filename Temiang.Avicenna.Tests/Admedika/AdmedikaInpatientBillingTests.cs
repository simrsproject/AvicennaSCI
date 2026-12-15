using System;
using System.Data;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common.Admedika;

namespace Temiang.Avicenna.Tests.Admedika
{
    [TestClass]
    public class AdmedikaInpatientBillingTests
    {
        private static DataTable Billing()
        {
            var table = new DataTable();
            foreach (var name in new[] { "GroupCode", "GroupName", "ItemID", "ItemName" })
                table.Columns.Add(name, typeof(string));
            table.Columns.Add("IssueDate", typeof(DateTime));
            foreach (var name in new[] { "Quantity", "GrossAmount", "DiscountAmount" })
                table.Columns.Add(name, typeof(decimal));
            table.Rows.Add("LAB", "Laboratory", "TEST1", "Test one", new DateTime(2026, 1, 1), 1m, 100m, 10m);
            table.Rows.Add("LAB", "Laboratory", "TEST1", "Test one", new DateTime(2026, 1, 2), 2m, 200m, 20m);
            table.Rows.Add("DRUG", "Pharmacy", "DRUG1", "Drug one", new DateTime(2026, 1, 2), 1m, 50m, 0m);
            return table;
        }

        private static FinalBillPayload Build(DataTable billing, bool final, DateTime? discharge,
            DateTime? admission = null)
        {
            var helper = typeof(Temiang.Avicenna.Module.RADT.Admedika.AdmedikaInpatientDialog).Assembly
                .GetType("Temiang.Avicenna.Module.RADT.Admedika.AdmedikaInpatientHelper", true);
            return (FinalBillPayload)helper.GetMethod("BuildBill", BindingFlags.Static | BindingFlags.Public)
                .Invoke(null, new object[]
                {
                    new AdmedikaClaimTransaction { CardNo = "0000000000000000", ClID = "TEST" },
                    billing, "J06.9", admission ?? new DateTime(2026, 1, 1), discharge, final, "TEST", null, "UAT", "tester"
                });
        }

        [TestMethod]
        public void InterimBill_PreservesRepeatedItemsAndGrossDiscountSeparately()
        {
            var bill = Build(Billing(), false, null);
            Assert.AreEqual("N", bill.FinalFlag);
            Assert.AreEqual("350", bill.TotAmountDue);
            Assert.AreEqual("3", bill.TotItems);
            Assert.AreEqual(2, bill.ItemizedBill.Length);
            Assert.AreEqual(2, bill.ItemizedBill[0].ItemList.Length);
            Assert.AreEqual("100", bill.ItemizedBill[0].ItemList[0].TotPrice);
            Assert.AreEqual("10", bill.ItemizedBill[0].ItemList[0].Discount);
            Assert.AreEqual("02012026", bill.ItemizedBill[0].ItemList[1].DateIssue);
            Assert.AreEqual(string.Empty, bill.ItemizedBill[0].ItemList[0].BenID);
        }

        [TestMethod]
        public void FinalBill_RequiresDischargeDate()
        {
            try { Build(Billing(), true, null); Assert.Fail("Expected discharge date validation."); }
            catch (TargetInvocationException ex) { Assert.IsInstanceOfType(ex.InnerException, typeof(InvalidOperationException)); }
        }

        [TestMethod]
        public void FinalBill_FormatsAdmissionAndDischargeWithTime()
        {
            var bill = Build(Billing(), true, new DateTime(2026, 1, 3, 10, 15, 0));
            Assert.AreEqual("Y", bill.FinalFlag);
            Assert.AreEqual("01012026 000000", bill.DateAdmission);
            Assert.AreEqual("03012026 101500", bill.DateDischarge);
        }

        [TestMethod]
        public void FinalBill_AllowsSubmissionAfterDischargeWithoutChangingRecordedTime()
        {
            var admission = DateTime.Today.AddDays(-2).AddHours(8);
            var discharge = DateTime.Today.AddDays(-1).AddHours(13);
            var bill = Build(Billing(), true, discharge, admission);
            Assert.AreEqual(discharge.ToString("ddMMyyyy HHmmss"), bill.DateDischarge);
        }

        [TestMethod]
        public void FinalBill_RejectsDischargeBeforeAdmission()
        {
            AssertDateError(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-2),
                "Discharge date and time cannot be before admission.");
        }

        [TestMethod]
        public void FinalBill_RejectsFutureDischargeWithSpecificMessage()
        {
            AssertDateError(DateTime.Today.AddDays(-1), DateTime.Now.AddDays(1),
                "Discharge date and time cannot be in the future.");
        }

        [TestMethod]
        public void FinalBill_RejectsFutureAdmissionWithSpecificMessage()
        {
            AssertDateError(DateTime.Now.AddDays(1), DateTime.Now.AddDays(2),
                "Admission date and time cannot be in the future.");
        }

        private static void AssertDateError(DateTime admission, DateTime discharge, string message)
        {
            try
            {
                Build(Billing(), true, discharge, admission);
                Assert.Fail("Expected date validation.");
            }
            catch (TargetInvocationException ex)
            {
                Assert.IsInstanceOfType(ex.InnerException, typeof(InvalidOperationException));
                StringAssert.StartsWith(ex.InnerException.Message, message);
            }
        }
    }
}
