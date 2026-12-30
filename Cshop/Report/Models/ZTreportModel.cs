using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Script.Serialization;

namespace Claw.Modules.Eshop.Models
{
    public class ZTreportModel
    {
        private static string[] _emptyStrs = new string[9];

        [ScriptIgnore(ApplyToOverrides = true)]
        public string[] EmptyStrs { get { return _emptyStrs; } }

        #region TerminalReconciliation
        public class TerminalReconciliation
        {
            public string Name { get; set; }

            public int Count { get; set; }

            public decimal Total { get; set; }

            public override string ToString()
            {
                return new { Name, Count, Total }.ToString();
            }
        } 
        #endregion

        #region VatModel
        public class VatModel
        {
            public decimal Value { get; set; }

            [Display(Name = "mva {0}%")]
            public OMoneyMc TotalVat { get; set; }

            public override string ToString()
            {
                return new { Value, TotalVat }.ToString();
            }
        }
        #endregion

        #region PaymentModel
        public class PaymentModel
        {
            public int Id { get; set; }

            public string Name { get; set; }

            [Display(Name = "Total inkl. mva")]
            public OMoneyMc TotalInc { get; set; }

            [Display(Name = "Total eks mva")]
            public OMoneyMc TotalExc { get; set; }

            public List<VatModel> Vats { get; set; }

            public override string ToString()
            {
                return new { Name, TotalInc }.ToString();
            }
        }
        #endregion

        public long Id => Date.IsNull() ? 0 : Date.Value.Value.ToFileTime();
        public ODateTime Date { get; set; }
        public byte Type { get; set; }
        public int? RegisterId { get; set; }

        public string RegisterTxt => Type.InList(OrderType.Web) ? "Netthandel".ModLocalize() : string.Format("{0}: {1}", "Kassapunkt".ModLocalize(), RegisterId ?? 0);

        public string PayTotalTxt => RegisterId == null ? "Totalt".ModLocalize() : "Totalt kontantsalg".ModLocalize();

        public List<PaymentModel> Payments { get; set; }
        public List<TerminalReconciliation> TerminalRecons { get; set; }
        public List<TerminalReconciliation> TerminalReconsGcSale { get; set; }

        [Display(Name = "Kredittsalg")]
        public string CreditTxt  { get; set; }

        [Display(Name = "Fakt.nr")]
        public int CreditCount { get; set; }
        public string CreditRow { get; set; }

        [Display(Name = "Total inkl. mva")]
        public OMoneyMc CreditTotalInc { get; set; }

        [Display(Name = "Total eks mva")]
        public OMoneyMc CreditTotalExc { get; set; }

        public List<VatModel> CreditVats { get; set; }

        [Display(Name = "Gavekort/Tilgodelapp")]
        public string GiftCardTxt => "Sum".ModLocalize();

        [Display(Name = "Totalt")]
        public OMoneyMc GiftCardSales { get; set; }

        [Display(Name = "Gitt ut tilgodelapp")]
        public OMoneyMc GiftCardSalesReturn { get; set; }

        [Display(Name = "Gitt ut tilgodelapp")]
        public OMoneyMc GiftCardSalesReturnAbs => -1 * GiftCardSalesReturn;

        [Display(Name = "Kjøp av gavekort")]
        public OMoneyMc GiftCardSalesNoReturn => GiftCardSales + GiftCardSalesReturn; 

        [Display(Name = "Kasseavstemming")]
        public string CashTxt => "Sum".ModLocalize();

        [Display(Name = "Bruk av kontanter")]
        public int CashTransactionNumber { get; set; }

        [Display(Name = "Inngåene beholdning")]
        public OMoneyMc TotalIncCash { get; set; }

        [Display(Name = "Utgående beholdning")]
        public OMoneyMc TotalTakeOutCash { get; set; }

        [Display(Name = "Opptalt beholdning")]
        public OMoneyMc ActualCashHoldingTotal { get; set; }

        [Display(Name = "Betalingsform")]
        public string TitlePayments { get { return null; } }

        [Display(Name = "Totaltsalg")]
        public string TotalTxt { get { return null; } }

        [Display(Name = "Gand total salg")]
        public string GrandTotalTxt { get { return null; } }

        [Display(Name = "Total inkl. mva")]
        public OMoneyMc TotalInc { get; set; }

        [Display(Name = "Total eks mva")]
        public OMoneyMc TotalExc { get; set; }
        public List<VatModel> TotalVats { get; set; }

        public string TotalPaymentsTxt => "Totalt betaling".ModLocalize();

        public string TotalIncTxt => "Total salg".ModLocalize();
        public OMoneyMc TotalInc2 { get; set; }

        public List<PaymentModel> TotalPayments { get; set; }

        public List<PaymentModel> TotalPaymentsGcSale { get; set; }

        public OMoneyMc TotalGiftCardSales { get; set; }

        [Display(Name = "Sum utgitt tilgodelapp")]
        public OMoneyMc TotalGiftCardSalesReturn { get; set; }

        [Display(Name = "Sum kjøp av gavekort")]
        public OMoneyMc TotalGiftCardSalesNoReturn => TotalGiftCardSales + TotalGiftCardSalesReturn;
        
        [Display(Name = "Sum salg kreditert")]
        public OMoneyMc TotalCreditTotalInc { get; set; }

        public OMoneyMc TotalCreditTotalExc { get; set; }
    }
}