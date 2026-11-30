using System;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;
using Temiang.Avicenna.BusinessObject;

namespace Temiang.Avicenna.Module.Finance.Master
{
    public partial class GuarantorEmbalaceRule : UserControl
    {
        // New control declarations; existing generated designers are not modified.
        protected Label lblStatus;
        protected Panel pnlSettings;
        protected CheckBox chkActive, chkCompound;
        protected RadDatePicker dtEffective;
        protected RadNumericTextBox txtAmount, txtCompoundAmount;

        private GuarantorPrescriptionFeeRule Rule
        {
            get { return (GuarantorPrescriptionFeeRule)ViewState["EmbalaceRule"]; }
            set { ViewState["EmbalaceRule"] = value; }
        }

        public void LoadRule(string guarantorID)
        {
            var installed = GuarantorPrescriptionFee.IsInstalled();
            ViewState["Installed"] = installed;
            pnlSettings.Visible = installed;
            lblStatus.Text = installed ? string.Empty : "Embalace configuration is not available. Please contact your administrator.";
            if (!installed) return;
            Rule = GuarantorPrescriptionFee.Load(guarantorID) ?? new GuarantorPrescriptionFeeRule();
            chkActive.Checked = Rule.IsActive;
            dtEffective.SelectedDate = Rule.EffectiveFrom;
            txtAmount.Value = Convert.ToDouble(Rule.NonCompoundAmount);
            chkCompound.Checked = Rule.IsCompoundEnabled;
            txtCompoundAmount.Value = Convert.ToDouble(Rule.CompoundAmount);
        }

        public void SetEditMode(bool editable)
        {
            ViewState["Editable"] = editable;
            chkActive.Enabled = chkCompound.Enabled = editable;
            dtEffective.Enabled = editable;
            txtAmount.ReadOnly = txtCompoundAmount.ReadOnly = !editable;
        }

        public string ValidationMessage()
        {
            if (!(bool)(ViewState["Installed"] ?? false)) return null;
            if (!dtEffective.SelectedDate.HasValue || !txtAmount.Value.HasValue || txtAmount.Value < 0)
                return "A valid Effective From date and Non Compound Amount are required.";
            if (!txtCompoundAmount.Value.HasValue || txtCompoundAmount.Value < 0)
                return "A valid Compound Additional Amount is required.";
            return null;
        }

        public void SaveRule(string guarantorID, string userID)
        {
            if (!(bool)(ViewState["Installed"] ?? false)) return;
            var rule = Rule;
            // Saving an unrelated guarantor does not create an unused fee rule.
            if (rule.Version == null && !chkActive.Checked) return;
            rule.IsActive = chkActive.Checked;
            rule.EffectiveFrom = dtEffective.SelectedDate.Value.Date;
            rule.NonCompoundAmount = Convert.ToDecimal(txtAmount.Value.Value);
            rule.IsCompoundEnabled = chkCompound.Checked;
            rule.CompoundAmount = Convert.ToDecimal(txtCompoundAmount.Value.Value);
            GuarantorPrescriptionFee.Save(guarantorID, rule, userID);
        }

    }
}
