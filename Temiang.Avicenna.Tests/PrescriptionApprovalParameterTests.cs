using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;

namespace Temiang.Avicenna.Tests
{
    [TestClass]
    public class PrescriptionApprovalParameterTests
    {
        private const string ParameterName = "IsPrescriptionBlockApprovalIfStockMovementExists";

        [TestMethod]
        public void ParameterDefinition_HasValidNameAndYesDefault()
        {
            Assert.IsTrue(ParameterName.Length <= 50, "ParameterID must be <= 50 characters.");
            Assert.IsNotNull(Enum.Parse(typeof(AppParameter.ParameterItem), ParameterName));

            var defaultValue = AppParameter.GetDefaultRecordValue(ParameterName);
            Assert.IsFalse(string.IsNullOrWhiteSpace(defaultValue));

            var parts = defaultValue.Split('|');
            Assert.AreEqual(4, parts.Length);
            Assert.AreEqual("Yes", parts[1]);
        }

        [TestMethod]
        public void AppSessionParameter_ExposesBooleanProperty()
        {
            var property = typeof(AppSession.Parameter).GetProperty(ParameterName);

            Assert.IsNotNull(property);
            Assert.AreEqual(typeof(bool), property.PropertyType);
            Assert.IsTrue(property.GetMethod.IsStatic);
        }
    }
}
