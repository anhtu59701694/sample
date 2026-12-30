namespace Claw.Modules.Eshop.Domain
{
    public partial class ZReportDetail
    {
        public virtual int Id { get; set; }
        public virtual int? ReportId { get; set; }
        public virtual int? CategoryId { get; set; }
        public virtual float? TotalExc { get; set; }
        public virtual float? TotalVAT { get; set; }
        public virtual float? TotalInc { get; set; }
        public virtual string CategoryName { get; set; }
    }
}