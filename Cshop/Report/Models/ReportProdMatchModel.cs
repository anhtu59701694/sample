using System.Linq;
using Claw.Modules.Eshop;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportProdMatchModel
    {

        #region SearchModel
        public class SearchModel
        {
            [Required(ErrorMessage = StringTable.ErrMsgRequiredField)]
            public int? Month { get; set; }

            [Display(Name = "Category")]
            public int? CategoryId { get; set; }

            [Display(Name = "Supplier")]
            public int? SupplierId { get; set; }

            [Display(Name = "Manufacturer")]
            public int? ManufacturerId { get; set; }
        }
        
        #endregion

        [Display(Name = "Product id")]
        public int Id { get; set; }

        [Display(Name = "SKU")]
        public string SKU { get; set; }

        [Display(Name = "Supplier")]
        public string SupplierName { get; set; }

        [Display(Name = "Manufacturer")]
        public string ManufacturerName { get; set; }

        [Display(Name = "Product name")]
        public string Name { get; set; }

        public bool Deleted { get; set; }

        [Display(Name = "Qty in stock")]
        public int StockQty { get; set; }

        [Display(Name = "Qty sold {0}")]
        public int Quantity0 { get; set; }

        [Display(Name = "Qty sold {1}")]
        public int Quantity1 { get; set; }

        [Display(Name = "Qty sold {2}")]
        public int Quantity2 { get; set; }

        [Display(Name = "Qty sold {3}")]
        public int Quantity3 { get; set; }
    }
}