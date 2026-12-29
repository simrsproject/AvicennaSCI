using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;

namespace Temiang.Avicenna.Module.RADT.Master
{
    public partial class ServiceRoomAliasDetail : BaseUserControl
    {
        private object _dataItem;

        public object DataItem
        {
            get { return _dataItem; }
            set { _dataItem = value; }
        }

        protected override void OnDataBinding(EventArgs e)
        {
            StandardReference.InitializeIncludeSpace(cboBridgingType, AppEnum.StandardReference.BridgingType);

            if (DataItem is GridInsertionObject)
            {
                ViewState["IsNewRecord"] = true;

                chkIsActive.Checked = true;
                return;
            }
            ViewState["IsNewRecord"] = false;

            var bridgingType = Convert.ToString(DataBinder.Eval(DataItem, ClassBridgingMetadata.ColumnNames.SRBridgingType));
            var bridgingId = Convert.ToString(DataBinder.Eval(DataItem, ClassBridgingMetadata.ColumnNames.BridgingID));
            var bridgingName = Convert.ToString(DataBinder.Eval(DataItem, ClassBridgingMetadata.ColumnNames.BridgingName));

            ComboBox.SelectedValue(cboBridgingType, bridgingType);
            cboBridgingType_SelectedIndexChanged(null, new RadComboBoxSelectedIndexChangedEventArgs(string.Empty, string.Empty, cboBridgingType.SelectedValue, string.Empty));

            // Pastikan nilai BridgingID yang tersimpan tersedia di item combo sebelum dipilih,
            // karena saat edit form dibuka daftar item belum tentu sudah terisi ulang.
            if (!string.IsNullOrEmpty(bridgingId) && cboServiceUnitAliasID.Items.FindItemByValue(bridgingId) == null)
            {
                cboServiceUnitAliasID.Items.Add(new RadComboBoxItem(bridgingName, bridgingId));
            }
            ComboBox.SelectedValue(cboServiceUnitAliasID, bridgingId);

            txtServiceUnitAliasName.Text = bridgingName;
            chkIsActive.Checked = Convert.ToBoolean(DataBinder.Eval(DataItem, ClassBridgingMetadata.ColumnNames.IsActive));
        }

        protected void cboBridgingType_SelectedIndexChanged(object o, RadComboBoxSelectedIndexChangedEventArgs e)
        {
            cboServiceUnitAliasID.Items.Clear();
            cboServiceUnitAliasID.SelectedIndex = -1;
            cboServiceUnitAliasID.Text = string.Empty;

            var bridgingType = e.Value ?? string.Empty;
            var bridgingText = e.Text ?? string.Empty;

            if (bridgingType == AppEnum.BridgingType.BPJS.ToString() && Common.Helper.IsBpjsIntegration)
            {
            }
            else if (bridgingType == AppEnum.BridgingType.RS_ONLINE.ToString() && Common.Helper.IsRsOnlineIntegration)
            {
                var svc = new Common.RsOnline.Service();
                var response = svc.ReferensiTempatTidur();
                if (response?.TempatTidur != null && response.TempatTidur.Any())
                {
                    cboServiceUnitAliasID.Items.Add(new RadComboBoxItem(string.Empty, string.Empty));
                    foreach (var item in response.TempatTidur)
                    {
                        cboServiceUnitAliasID.Items.Add(new RadComboBoxItem(item.NamaTt, item.KodeTt));
                    }
                }
            }
            else if (bridgingType == AppEnum.BridgingType.Inhealth.ToString() && Common.Helper.IsInhealthIntegration)
            {
                var collTitle = new AppStandardReferenceItemCollection();
                collTitle.Query.Where(
                    collTitle.Query.StandardReferenceID == AppEnum.StandardReference.InhealthClassType,
                    collTitle.Query.IsActive == true
                    );
                collTitle.Query.OrderBy(collTitle.Query.ItemID.Ascending);
                collTitle.LoadAll();
                cboServiceUnitAliasID.Items.Add(new RadComboBoxItem(string.Empty, string.Empty));
                foreach (var item in collTitle)
                {
                    cboServiceUnitAliasID.Items.Add(new RadComboBoxItem(item.ItemID + " - " + item.ItemName, item.ItemID));
                }
            } else if (bridgingType.ToLower() == AppParameter.GetParameterValue(AppParameter.ParameterItem.SatuSehatBridgingTypeID).ToLower())
            {
                if (bridgingText.Length < 3)
                {
                    cboServiceUnitAliasID.Items.Clear();
                    cboServiceUnitAliasID.SelectedIndex = -1;
                    cboServiceUnitAliasID.Text = string.Empty;
                    return;
                }

                var util = new Bridging.SatuSehat.Utils();
                var token = string.Empty;
                cboServiceUnitAliasID.Items.Clear();
                var response = util.RestClientGet(String.Concat("Location?name==", bridgingText), string.Empty, ref token);
                if (response.StatusCode == System.Net.HttpStatusCode.Created || response.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    var searchResponse = JsonConvert.DeserializeObject<Temiang.Avicenna.Bridging.SatuSehat.BusinessObject.Master.Location.LocationSearchResponse>(response.Content);
                    if (searchResponse.Total > 0)
                    {
                        foreach (var item in searchResponse.Entry)
                        {
                            cboServiceUnitAliasID.Items.Add(new RadComboBoxItem(item.Resource.Name, item.Resource.Id));
                        }
                    }
                    cboServiceUnitAliasID.Items.Add(new RadComboBoxItem("Not found, create a new Bridging ID when saving", "CREATE"));
                }
            }
        }

        protected void cboServiceUnitAliasID_SelectedIndexChanged(object o, RadComboBoxSelectedIndexChangedEventArgs e)
        {
            if (cboBridgingType.SelectedValue == AppEnum.BridgingType.BPJS.ToString() && Common.Helper.IsBpjsIntegration)
            {
            }
            else if (cboBridgingType.SelectedValue == AppEnum.BridgingType.Inhealth.ToString() && Common.Helper.IsInhealthIntegration)
            {
                var collTitle = new AppStandardReferenceItem();
                collTitle.Query.es.Top = 1;
                collTitle.Query.Where(
                    collTitle.Query.StandardReferenceID == AppEnum.StandardReference.InhealthClassType,
                    collTitle.Query.ItemID == cboServiceUnitAliasID.SelectedValue
                    );
                if (collTitle.Query.Load()) txtServiceUnitAliasName.Text = collTitle.ItemName;
            }


            if ((cboBridgingType.SelectedValue ?? string.Empty).ToLower() == AppParameter.GetParameterValue(AppParameter.ParameterItem.SatuSehatBridgingTypeID).ToLower())
                cboServiceUnitAliasID.Filter = RadComboBoxFilter.None;
            else
                cboServiceUnitAliasID.Filter = RadComboBoxFilter.Contains;
        }

        protected void customValidator_ServerValidate(object source, ServerValidateEventArgs args)
        {
            //Check duplicate key
            if (ViewState["IsNewRecord"].Equals(true))
            {
                var coll = (ServiceRoomBridgingCollection)Session["collServiceRoomBridging"];

                string itemID = cboServiceUnitAliasID.SelectedValue;
                bool isExist = false;
                foreach (var item in coll)
                {
                    if (item.BridgingID.Equals(itemID) && item.SRBridgingType.Equals(cboBridgingType.SelectedValue))
                    {
                        isExist = true;
                        break;
                    }
                }
                if (isExist)
                {
                    args.IsValid = false;
                    ((CustomValidator)source).ErrorMessage = string.Format("Bridging ID : {0} already exist", itemID);
                }
            }
        }

        public String BridgingType
        {
            get { return cboBridgingType.SelectedValue; }
        }

        public String BridgingTypeName
        {
            get { return cboBridgingType.Text; }
        }

        public String BridgingID
        {
            get { return string.IsNullOrEmpty(cboServiceUnitAliasID.SelectedValue) ? cboServiceUnitAliasID.Text : cboServiceUnitAliasID.SelectedValue; }
        }

        public String BridgingName
        {
            get
            {
                return string.IsNullOrWhiteSpace(txtServiceUnitAliasName.Text) ? (Helper.FindControlRecursive(this.Page, "txtRoomName") as RadTextBox).Text : txtServiceUnitAliasName.Text;
            }
        }

        public Boolean IsActive
        {
            get { return chkIsActive.Checked; }
        }
    }
}