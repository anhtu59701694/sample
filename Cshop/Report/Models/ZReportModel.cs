using System.Collections.Generic;
using System.Web.Script.Serialization;
using Claw.Modules.Eshop;
using System;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using Claw.Modules.Eshop.Report;
using NHibernate.Mapping;

namespace Claw.Modules.Eshop.Models
{
    public class ZReportModel
    {
        private static string[] _emptyStrs = new string[8];

        [ScriptIgnore(ApplyToOverrides = true)]
        public string[] EmptyStrs { get { return _emptyStrs; } }

        public int Id { get { return ReportId; } }

        [Display(Name = "Z-rapport #")]
        public int ReportId { get; set; }

        [Display(Name = "Report date")]
        public ODateTime ReportDate { get; set; }
      
        [Display(Name = "Shop id")]
        public int? ShopId { get; set; }

        public string ShopName { get; set; }

        [Display(Name = "Org number")]
        public string OrgNum { get; set; }

        public string ShopAddress { get; set; }

        public string ShopWeb { get; set; }

        [Display(Name = "User id")]
        public int UserId { get; set; }

        [ScriptIgnore(ApplyToOverrides = true)]
        [Display(Name = "Z-rapport laget av {0} for registeret #: {1}")]
        public string ReportBy { get { return string.Format(this.GetDisplayName(m => m.ReportBy), UserName, CashRegisterNumber); } }

        [Display(Name = "User name")]
        public string UserName { get; set; }

        public int? RegistryNumber { get; set; }

        [Display(Name = "Fra sist z-rapport:")]
        public string TitleFromLastReport { get { return "                      "; } }

        [Display(Name = "Antall transaksjoner")]
        public int? TransactionNumber { get; set; }

        [Display(Name = "Totalt feil tillagte transaksjoner")]
        public int? WrongTransactionNumber { get; set; }

        [Display(Name = "Totalt rabatterte transaksjoner")]
        public int? RebatedTransactionNumber { get; set; }

        [Display(Name = "Kombinert betaling (Gavekort/Kontant/Kort)")]
        public int? GiftcardTransactionNumber { get; set; }

        [Display(Name = "Antall korttransaksjoner")]
        public int? CreditcardTransactionNumber { get; set; }

        [Display(Name = "Antall kontanttransaksjoner")]
        public int? CashTransactionNumber { get; set; }

        [Display(Name = "Antall splitta betalinger")]
        public int? SplitTransactionNumber { get; set; }

        [Display(Name = "Totalt salg:")]
        public string TitleTotalSales { get { return null; } }

        [Display(Name = "Totalsum eks. mva")]
        public OMoney TotalExc { get; set; }

        [Display(Name = "Total mva")]
        public OMoney TotalVAT { get; set; }

        [Display(Name = "Totalsum inkl. mva")]
        public OMoney TotalInc { get; set; }

        [Display(Name = "Antall fakturatransaksjoner")]
        public int? FakturaTransactionNumber { get; set; }

        [Display(Name = "Fakturabetaling:")]
        public string TitlePaymentFaktura { get { return null; } }

        [Display(Name = "Totalsum eks. mva for fakturabetaling")]
        public OMoney TotalExcFaktura { get; set; }

        [Display(Name = "Total mva for fakturabetaling")]
        public OMoney TotalVATFaktura { get; set; }

        [Display(Name = "Totalsum inkl. mva for fakturabetaling")]
        public OMoney TotalIncFaktura { get; set; }

        #region ShowFaktura
        public bool ShowFaktura
        {
            get
            {
                return !FakturaTransactionNumber.IsNullOrZero() || !TotalExcFaktura.IsNullOrZero() || !TotalVATFaktura.IsNullOrZero() || !TotalIncFaktura.IsNullOrZero();
            }
        } 
        #endregion

        [Display(Name = "Gavekort betaling:")]
        public string TitlePaymentGiftcard { get { return null; } }

        [Display(Name = "Totalsum eks. mva for gavekortbetaling")]
        public OMoney TotalExcGiftcard { get; set; }

        [Display(Name = "Total mva for gavekortbetaling")]
        public OMoney TotalVATGiftcard { get; set; }

        [Display(Name = "Totalsum inkl. mva for gavekortbetaling")]
        public OMoney TotalIncGiftcard { get; set; }

        #region ShowGiftcard
        public bool ShowGiftcard
        {
            get
            {
                return !GiftcardTransactionNumber.IsNullOrZero() || !TotalExcGiftcard.IsNullOrZero() || !TotalVATGiftcard.IsNullOrZero() || !TotalIncGiftcard.IsNullOrZero();
            }
        }
        #endregion

        [Display(Name = "Kortbetaling:")]
        public string TitlePaymentCreditcard { get { return null; } }

        [Display(Name = "Totalsum eks. mva for kortbetaling")]
        public OMoney TotalExcCreditcard { get; set; }

        [Display(Name = "Total mva for kortbetaling")]
        public OMoney TotalVATCreditcard { get; set; }

        [Display(Name = "Totalsum inkl. mva for kortbetaling")]
        public OMoney TotalIncCreditcard { get; set; }

        #region ShowCreditcard
        public bool ShowCreditcard
        {
            get
            {
                return !CreditcardTransactionNumber.IsNullOrZero() || !TotalExcCreditcard.IsNullOrZero() || !TotalVATCreditcard.IsNullOrZero() || !TotalIncCreditcard.IsNullOrZero();
            }
        }
        #endregion

        [Display(Name = "Kontantbetaling:")]
        public string TitlePaymentCash { get { return null; } }

        [Display(Name = "Totalsum eks. mva for kontantbetaling")]
        public OMoney TotalExcCash { get; set; }

        [Display(Name = "Total mva for kontantbetaling")]
        public OMoney TotalVATCash { get; set; }

        [Display(Name = "Totalsum inkl. mva for kontantbetaling")]
        public OMoney TotalIncCash { get; set; }

        #region ShowCash
        public bool ShowCash
        {
            get
            {
                return !CashTransactionNumber.IsNullOrZero() || !TotalExcCash.IsNullOrZero() || !TotalVATCash.IsNullOrZero() || !TotalIncCash.IsNullOrZero();
            }
        }
        #endregion

        public string ShiftName { get; set; }

        [Display(Name = "Avstemming fra terminal:")]
        public string TitleRecon { get { return null; } }

        [Display(Name = "Number of reconciliation transactions")]
        public string ReconTransaction { get; set; }

        [Display(Name = "Total of reconciliation")]
        public string ReconSum { get; set; }

        [Display(Name = "Reconciliation of terminal")]
        public string ReconInfo { get; set; }

        #region ShowRecon
        public bool ShowRecon
        {
            get
            {
                return !ReconTransaction.IsNullOrEmpty() || !ReconSum.IsNullOrEmpty() || !ReconInfo.IsNullOrEmpty();
            }
        }
        #endregion

        public int? ReportIdOffline { get; set; }

        [Display(Name = "Endringer på beholdning på grunn av avrunding")]
        public OMoney TotalRoundingUp { get; set; }

        [Display(Name = "Registry #")]
        public int? CashRegisterNumber { get; set; }

        [Display(Name = "Offline transaction number")]
        public int? OfflineTransactionNumber { get; set; }

        public bool? IsOfflineMode { get; set; }

        [Display(Name = "Total remit were issued")]
        public OMoney TotalRemit { get; set; }

        [Display(Name = "Total sell gift card")]
        public OMoney TotalSellGiftcard { get; set; }

        [Display(Name = "Number of tilgodelapp were issued")]
        public int? RemitTransactionNumber { get; set; }

        [Display(Name = "Number of gift card transaction")]
        public int? SellGiftcardTransactionNumber { get; set; }

        [Display(Name = "Total remit were paid")]
        public OMoney TotalPaidByRemit { get; set; }

        [Display(Name = "Number of tilgodelapp were paid")]
        public int? TransactionPaidByRemit { get; set; }

        #region ShowRemit
        public bool ShowRemit
        {
            get
            {
                return false;
                //return !TotalRemit.IsNullOrZero() || !RemitTransactionNumber.IsNullOrZero() ||
                //       !TotalSellGiftcard.IsNullOrZero() || !TotalPaidByRemit.IsNullOrZero() || !TransactionPaidByRemit.IsNullOrZero();
            }
        }
        #endregion

        [Display(Name = "Opptelling av kassabeholdning")]
        public string CashSlipInfo { get; set; }

        [Display(Name = "Totalt kontantsalg")]
        public OMoney TotalCashSale { get; set; }

        [Display(Name = "Total in pettycash")]
        public OMoney TotalCashPetty { get; set; }

        [Display(Name = "Total kassabeholding etter endt dag")]
        public OMoney TotalCashSlip { get; set; }

        public int? TotalOfflineTransaction { get; set; }

        public ODateTime RDate { get; set; }

        [Display(Name = "Kontanter ved oppstart av dagen")]
        public OMoney StartCashHolding { get; set; }

        [Display(Name = "Sum kontanter siden sist z-report")]
        public OMoney ExpectedCashHoldingTotal { get; set; }

        [Display(Name = "Opptalt kontanter")]
        public OMoney ActualCashHoldingTotal { get; set; }

        [Display(Name = "Merknader")]
        public string CashHoldingNote { get; set; }

        [Display(Name = "Tilførte kontanter")]
        public OMoney TotalAddedCash { get; set; }

        [Display(Name = "Antall ganger tilført kontanter")]
        public int? AddedCashNumber { get; set; }

        [Display(Name = "Kontanter tatt ut fra kassen i løp av dagen")]
        public OMoney TotalTakeOutCash { get; set; }

        [Display(Name = "Antall ganger tatt kontanter fra kassen denne dagen")]
        public int? TakeOutCashNumber { get; set; }

        [Display(Name = "Antall ganger kassaskuff ble åpnet")]
        public int? OpenCashDrawerNumber { get; set; }

        [Display(Name = "Sum kontanter tatt ut for ivaretaking etter endt dag")]
        public OMoney EndTakeOutTotal { get; set; }

        [Display(Name = "Sum kontanter i kassaskuff etter endt dag")]
        public OMoney NextStartCashHolding { get; set; }

        #region ShowCashHolding
        public bool ShowCashHolding
        {
            get
            {
                return !StartCashHolding.IsNullOrZero() || !ExpectedCashHoldingTotal.IsNullOrZero() || !CashHoldingNote.IsNullOrEmpty()|| !ActualCashHoldingTotal.IsNullOrZero() ||
                    !TotalAddedCash.IsNullOrZero() || !AddedCashNumber.IsNullOrZero() || !TotalTakeOutCash.IsNullOrZero() || !TakeOutCashNumber.IsNullOrZero() || 
                    !OpenCashDrawerNumber.IsNullOrZero() || !EndTakeOutTotal.IsNullOrZero() || !NextStartCashHolding.IsNullOrZero();
            }
        }
        #endregion

        [Display(Name = "Kategori informasjon:")]
        public string TitleDetails { get { return null; } }

        [Display(Name = "Kategori informasjon")]
        public List<ZReportDetailModel> Details { get; set; }

        [Display(Name = "Total sum exclude VAT by category")]
        public OMoney DetailSumTotalExc { get; set; }

        [Display(Name = "Total sum VAT by category")]
        public OMoney DetailSumTotalVAT { get; set; }

        [Display(Name = "Total sum include VAT by category")]
        public OMoney DetailSumTotalInc { get; set; }

        #region ComputeDetailSum

        public void ComputeDetailSum()
        {
            if (Details == null) return;

            DetailSumTotalExc = Details.Sum(x => (decimal?)x.TotalExc) ?? 0;
            DetailSumTotalVAT = Details.Sum(x => (decimal?)x.TotalVAT) ?? 0;
            DetailSumTotalInc = Details.Sum(x => (decimal?)x.TotalInc) ?? 0;
        } 

        #endregion
    }
}