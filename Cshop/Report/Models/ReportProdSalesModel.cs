using System.Linq;
using Claw.Modules.Eshop;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportProdSalesModel
    {
        public enum FilterType
        {
            [Display(Name = "All products")] All = 0,
            [Display(Name = "Products in categories")] Category = 1,
            [Display(Name = "Product id(s)")] ProductId = 2,
            [Display(Name = "Open product")] OpenProduct = 3
        }

        #region SearchModel

        [CustomValidation(typeof(SearchModel), "Validate")]
        public class SearchModel
        {
            [Display(Name = "Start date")]
            [Required(ErrorMessage = StringTable.ErrMsgRequiredField)]
            public ODateTime FromDate { get; set; }

            [Display(Name = "End date")]
            public ODateTime ToDate { get; set; }

            public byte Type { get; set; }

            [Display(Name = "Include products")]
            public int PFilter { get; set; }

            [Display(Name = "Use commas to seperate multiple product ids")]
            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string ProductIds { get; set; }

            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string CategoryIds { get; set; }

            #region Validate
            public static ValidationResult Validate(SearchModel obj, ValidationContext cxt)
            {
                if (obj == null) return null;

                foreach (var prop in typeof(SearchModel).GetProperties()
                    .Where(x => x.CanWrite && x.PropertyType == typeof(string)))
                {
                    var val = (string)prop.GetValue(obj);
                    if (val != null) prop.SetValue(obj, val.UrlDecode());
                }

                if (!obj.PFilter.InList(FilterType.Category)) obj.CategoryIds = null;
                if (!obj.PFilter.InList(FilterType.ProductId)) obj.ProductIds = null;
                if (obj.PFilter.InList(FilterType.OpenProduct)) obj.ProductIds = "1";

                return null;
            }
            #endregion
        }
        
        #endregion

        [Display(Name = "Product id")]
        public int Id { get; set; }

        [Display(Name = "SKU")]
        public string SKU { get; set; }
        public string Barcode { get; set; }

        [Display(Name = "Supplier")]
        public string SupplierName { get; set; }

        [Display(Name = "Manufacturer")]
        public string ManufacturerName { get; set; }

        [Display(Name = "Product name")]
        public string Name { get; set; }

        public bool Deleted { get; set; }

        [Display(Name = "Unit sold")]
        public int Quantity { get; set; }

        [Display(Name = "Bought customers")]
        public int Customers { get; set; }

        [Display(Name = "Price (excl. VAT)")]
        public OMoney Price { get; set; }

        [Display(Name = "Cost price (excl. VAT)")]
        public OMoney CostPrice { get; set; }

        [Display(Name = "Total cost (incl. VAT)")]
        public OMoney TotalCost { get; set; }

        [Display(Name = "Total cost (excl. VAT)")]
        public OMoney TotalCostExcl { get; set; }

        [Display(Name = "Total sales (incl. VAT)")]
        public OMoney TotalSales { get; set; }

        [Display(Name = "Total discount (incl. VAT)")]
        public OMoney TotalDiscount { get; set; }

        [Display(Name = "Total shipping")]
        public OMoney TotalShippingCost { get; set; }

        [Display(Name = "Gross profit")]
        public OMoney Profit
        {
            get { return TotalCost == null ? null : TotalSales.Value - TotalCost.Value; }
        }

        [Display(Name = "Stock quantity")]
        public int StockQty { get; set; }
    }
}