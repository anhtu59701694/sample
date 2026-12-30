using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using NPOI.HSSF.Record;
using System;

namespace Claw.Modules.Eshop.Models
{
    public class ReportInvoiceModel
    {
        #region PaymentModel
        public class PaymentModel
        {
            public int Id { get; set; }

            public string Name { get; set; }

            public OMoneyMc Total { get; set; }

            public OMoneyMc TotalGcSales { get; set; }

            public override string ToString()
            {
                return Total == null ? "" : Total.ToString();
            }
        }
        #endregion

        #region VatModel
        public class VatModel
        {
            public int Id { get; set; }

            public string Name { get; set; }

            public decimal Value { get; set; }

            public decimal PaymentCost { get; set; }

            public decimal ShippingCost { get; set; }

            public OMoneyMc Total { get; set; }

            public OMoneyMc Total2 { get { return ((((decimal?)Total) ?? 0) + ShippingCost + PaymentCost) * Value / (1 + Value); } }

            public OMoneyMc Total3 { get { return ((((decimal?)Total) ?? 0) + ShippingCost + PaymentCost) / (1 + Value); } }

            public override string ToString()
            {
                return Total == null ? "" : Total.ToString();
            }

            public bool IsEmpty() { return PaymentCost == 0m && ShippingCost == 0m && (((decimal?)Total) ?? 0) == 0m; }

        }
        #endregion

        [Display(Name = "Faktura")]
        public int Id { get; set; }

        [Display(Name = "Order id")]
        public int OrderId { get; set; }

        public string Currency { get; set; }

        [Display(Name = "Dato")]
        public ODateTime CreatedDate { get; set; }

        [Display(Name = "Dato")]
        public string CreatedDateTxt { get { return CreatedDate == null ? "" : CreatedDate.TextF; } }

        [Display(Name = "Tilbake")]
        public string Credited { get; set; }

        public string CardType { get; set; }
        public decimal? CardAmount { get; set; }

        public int? PaymentMethodId { get; set; }

        #region OrderTotal
        
        [Display(Name = "Order total (Incl. VAT)")]
        public OMoneyMc OrderTotal { get; set; }
        /*{
            get
            {
                if (PaymentMethodId != null && PaymentMethods != null)
                {
                    var itm = PaymentMethods.FirstOrDefault(x => x.Id == PaymentMethodId);
                    if (itm != null) return itm.Total;
                }
                return new OMoneyMc();
            }
            set
            {
                if (PaymentMethodId != null && PaymentMethods != null)
                {
                    var itm = PaymentMethods.FirstOrDefault(x => x.Id == PaymentMethodId);
                    if (itm != null) itm.Total = value ?? new OMoneyMc();
                }
            }
        }*/ 

        #endregion

        [Display(Name = "Salg ex. mva")]
        public OMoneyMc OrderTotalNoVAT { get; set; }

        [Display(Name = "Discount total")]
        public OMoneyMc DiscountTotal { get; set; }

        [Display(Name = "Levering (inkl. mva)")]
        public OMoneyMc PaymentCost { get; set; }

        [Display(Name = "Betaling (inkl. mva)")]
        public OMoneyMc ShippingCost { get; set; }

        public decimal ShippingVat { get; set; }

        public decimal PaymentVat { get; set; }

        [Display(Name = "(inkl. mva)")]
        public string IncVat { get { return null;} }

        [Display(Name = "Giftcard sales")]
        public OMoneyMc GiftCardSales { get; set; }

        public List<PaymentModel> PaymentMethods { get; set; }

        public List<VatModel> Vats { get; set; }
    }
}