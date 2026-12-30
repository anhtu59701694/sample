using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportInvoiceSummaryModel
    {
        public string Currency { get; set; }

        [Display(Name = "Totalt alle")]
        public OMoneyMc Total { get; set; }

        /// <summary>Total all sales that have VAT</summary>
        [Display(Name = "Totalt alle salg som har mva")]
        public OMoneyMc TotalHasVat { get; set; }
               
        /// <summary>Total all sales that have not VAT</summary>
        [Display(Name = "Totalt alle salg som ikke har mva")]
        public OMoneyMc TotalNotHasVat { get; set; }

        /// <summary>Total all sales ex. vat </summary>
        [Display(Name = "Totalt (eks. mva)")]
        public OMoneyMc TotalExclVat { get; set; }

        [Display(Name = "Totalt levering (inkl. mva)")]
        public OMoneyMc TotalPayment { get; set; }

        public OMoneyMc TotalPaymentExc { get; set; }

        [Display(Name = "Totalt betaling (inkl. mva)")]
        public OMoneyMc TotalShipping { get; set; }

        public OMoneyMc TotalShippingExc { get; set; }

        [Display(Name = "Total giftcard sales")]
        public OMoneyMc TotalGiftCardSales { get; set; }

        public List<ReportInvoiceModel.VatModel> Vats { get; set; }
    }
}