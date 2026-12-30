using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using Claw.Modules.Eshop.Domain;
using Newtonsoft.Json;

namespace Claw.Modules.Eshop.Models
{
    public partial class ReportGiftCardModel : BaseExModel<Domain.ReportGiftCard>
    {

        [Display(Name = "Customer Id")]
        public int? CustomerId { get; set; }

        [Display(Name = "Customer name")]
        public string CustName { get; set; }

        [Display(Name = "Gavekort/Tilgodelapp")]
        public string Name { get; set; }

        public string Code { get; set; }

        public string CodeFm
        {
            get { return Code == null ? null : Code.ToCharArray().Select((c, i) => ((i%4) == 0 ? " " : "") + c).ToString("").Trim(); } 
            set { Code = value == null ? null : Regex.Replace(value, @"\s+",""); }
        }

        [Display(Name = "Bar code")]
        public string BarCode { get; set; }

        public OMoney Amount { get; set; }

        public OMoney Balance { get; set; }

        [Display(Name = "Issued date")]
        public ODateTime IssuedDate { get; set; }

        [Display(Name = "Expired date")]
        public ODateTime ExpiredDate { get; set; }

        public ODateTime ModifiedDate { get; set; }

        [Display(Name = "Activated")]
        public bool Active { get; set; }

        [Display(Name= "Tilgodelapp")]
        public bool CreditNote { get; set; }

        public bool Gavekort => !CreditNote;

        public int? OrderDetailId { get; set; }

        [Display(Name = "Order#")]
        public int? OrderId { get; set; }

        [Display(Name = "Payment name")]
        public string OrderPaymentName { get; set; }

        [Display(Name = "Return from order#")]
        public int? Credited { get; set; }
    }
}