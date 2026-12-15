using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Admedika;
using Temiang.Avicenna.Module.RADT.Admedika;

namespace Temiang.Avicenna.Tests.Admedika
{
    [TestClass]
    public class AdmedikaDailyMonitoringFormTests
    {
        [TestMethod]
        public void All_ContainsDailyMonitoringForms()
        {
            Assert.AreEqual(48, AdmedikaDailyMonitoringForm.All.Count);
        }

        [TestMethod]
        public void All_ContainsBodyWeightForm()
        {
            var form = AdmedikaDailyMonitoringForm.Get(
                AdmedikaConstant.DailyMonitoringFormID.DCM011I);

            Assert.IsNotNull(form);
            Assert.AreEqual(9, form.CategoryCode);
            StringAssert.Contains(form.Description, "Berat Badan");
        }

        [TestMethod]
        public void Get_ReturnsCategoryMapping()
        {
            Assert.AreEqual(1, AdmedikaDailyMonitoringForm.Get(
                AdmedikaConstant.DailyMonitoringFormID.DCM003C).CategoryCode);
            Assert.AreEqual(7, AdmedikaDailyMonitoringForm.Get(
                AdmedikaConstant.DailyMonitoringFormID.DCM012A).CategoryCode);
            Assert.AreEqual(10, AdmedikaDailyMonitoringForm.Get(
                AdmedikaConstant.DailyMonitoringFormID.DCM011H).CategoryCode);
            Assert.AreEqual(11, AdmedikaDailyMonitoringForm.Get(
                AdmedikaConstant.DailyMonitoringFormID.DCM015B).CategoryCode);
        }

        [TestMethod]
        public void Groups_ReturnsExpectedGroups()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    AdmedikaDailyMonitoringForm.GroupAdministration,
                    AdmedikaDailyMonitoringForm.GroupClinical,
                    AdmedikaDailyMonitoringForm.GroupGuarantee
                },
                AdmedikaDailyMonitoringForm.Groups.ToArray());
        }
    }
}
