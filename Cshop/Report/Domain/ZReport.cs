using System;
using System.Collections.Generic;
using System.Xml;
using Claw.Modules.Eshop.Helper;

namespace Claw.Modules.Eshop.Domain
{
    public partial class ZReport : Tuple<ZReportDetail>
    {
        public virtual int Id { get { return ReportId; } set {} }

        public virtual int ReportId { get; set; }
        public virtual DateTime ReportDate { get; set; }
        public virtual int UserId { get; set; }
        public virtual string UserName { get; set; }
        public virtual int? RegistryNumber { get; set; }
        public virtual int? TransactionNumber { get; set; }
        public virtual int? WrongTransactionNumber { get; set; }
        public virtual int? RebatedTransactionNumber { get; set; }
        public virtual int? CreditcardTransactionNumber { get; set; }
        public virtual int? CashTransactionNumber { get; set; }
        public virtual float? TotalExc { get; set; }
        public virtual float? TotalVAT { get; set; }
        public virtual float? TotalInc { get; set; }
        public virtual float? TotalExcCreditcard { get; set; }
        public virtual float? TotalVATCreditcard { get; set; }
        public virtual float? TotalIncCreditcard { get; set; }
        public virtual float? TotalExcCash { get; set; }
        public virtual float? TotalVATCash { get; set; }
        public virtual float? TotalIncCash { get; set; }
        public virtual PosSetting Shop { get; set; }
        public virtual int? SplitTransactionNumber { get; set; }
        public virtual string ShiftName { get; set; }
        public virtual string ReconTransaction { get; set; }
        public virtual string ReconSum { get; set; }
        public virtual string ReconInfo { get; set; }
        public virtual int? GiftcardTransactionNumber { get; set; }
        public virtual float? TotalExcGiftcard { get; set; }
        public virtual float? TotalVATGiftcard { get; set; }
        public virtual float? TotalIncGiftcard { get; set; }
        public virtual int? ReportIdOffline { get; set; }
        public virtual float? TotalRoundingUp { get; set; }
        public virtual int? CashRegisterNumber { get; set; }
        public virtual int? OfflineTransactionNumber { get; set; }
        public virtual bool? IsOfflineMode { get; set; }
        public virtual int? FakturaTransactionNumber { get; set; }
        public virtual float? TotalExcFaktura { get; set; }
        public virtual float? TotalVATFaktura { get; set; }
        public virtual float? TotalIncFaktura { get; set; }
        public virtual float? TotalRemit { get; set; }
        public virtual float? TotalSellGiftcard { get; set; }
        public virtual int? RemitTransactionNumber { get; set; }
        public virtual int? SellGiftcardTransactionNumber { get; set; }
        public virtual float? TotalPaidByRemit { get; set; }
        public virtual int? TransactionPaidByRemit { get; set; }
        public virtual string CashSlipInfo { get; set; }
        public virtual float? TotalCashSale { get; set; }
        public virtual float? TotalCashPetty { get; set; }
        public virtual float? TotalCashSlip { get; set; }
        public virtual int? TotalOfflineTransaction { get; set; }
        public virtual DateTime? RDate { get; set; }
        public virtual float? StartCashHolding { get; set; }
        public virtual float? ExpectedCashHoldingTotal { get; set; }
        public virtual float? ActualCashHoldingTotal { get; set; }
        public virtual string CashHoldingNote { get; set; }
        public virtual float? TotalAddedCash { get; set; }
        public virtual int? AddedCashNumber { get; set; }
        public virtual float? TotalTakeOutCash { get; set; }
        public virtual int? TakeOutCashNumber { get; set; }
        public virtual int? OpenCashDrawerNumber { get; set; }
        public virtual float? EndTakeOutTotal { get; set; }
        public virtual float? NextStartCashHolding { get; set; }

        public virtual IList<ZReportDetail> Details
        {
            get { return Get(ref _list0); }
            set { _list0 = value; }
        }

    }

    public partial class PosSetting
    {
        private Pos.Settings _raw;

        public virtual int Id { get { return LocationId; } set { } }

        public virtual int LocationId { get; set; }

        public virtual string LocationName { get; set; }

        public virtual string SettingValue { get; set; }

        public virtual Pos.Settings Data
        {
            get { return _raw ?? (_raw = new Pos.Settings(SettingValue)); }
        }
    }

    #region Settings
    namespace Pos
    {
        /// <summary>
        /// <Settings><ShopName Value="Spøteriet" /><ShopWeb Value="http://cshop-v1.claw3.vn" /><ShopAddress Value="Parkgata 3" />
        /// <ShopPhone Value="+47 400 08 401" /><ShopPostNumber Value="6003" /><ShopLocation Value="Ålesund" />
        /// <OrgNumber Value="980396665" /><ExpireReturn Value="30" /><AllowCredit Value="True" /><FooterReceipt Value="Velkommen tilbake!" /><IsReportDay Value="True" /></Settings>
        /// </summary>
        public class Settings
        {
            private XmlDocument _doc;

            public Settings(string xml)
            {
                _doc = new XmlDocument();
                _doc.LoadXml(xml);
            }

            public string ShopName { get { return GetValue("ShopName"); } }

            public string ShopWeb { get { return GetValue("ShopWeb"); } }

            public string ShopAddress { get { return GetValue("ShopAddress"); } }

            public string ShopPhone { get { return GetValue("ShopPhone"); } }

            public string ShopPostNumber { get { return GetValue("ShopPostNumber"); } }

            public string ShopLocation { get { return GetValue("ShopLocation"); } }

            public string OrgNumber { get { return GetValue("OrgNumber"); } }

            private string GetValue(string name)
            {
                XmlElement ele;
                if (_doc == null || _doc.DocumentElement == null ||
                    null == (ele = (XmlElement) _doc.DocumentElement.SelectSingleNode(name))) return string.Empty;

                return ele.GetAttribute("Value");
            }
        }
    } 
    #endregion
}

