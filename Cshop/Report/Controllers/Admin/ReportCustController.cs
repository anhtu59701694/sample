using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Mvc;
using System.Linq;
using AutoMapper;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using System.Web.UI.WebControls;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportCustController : BaseController
    {
        public ReportCustController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ReportCustModel.SearchModel searchInfo)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.SearchInfo = searchInfo ?? new ReportCustModel.SearchModel();
            ViewBag.CustGroups = CustGroupMgr.GetAll(this);
            ViewBag.Categories = Mapper.Map<List<Domain.Category>, List<CategoryModel>>(CategoryMgr.GetAllDom(this));

            return ClawView("Admin/ReportCustsIndex.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request, ReportCustModel.SearchModel searchInfo)
        {
            TrimReq(request);

            string sortField = "TotalSales";
            var keyword = GetKeyword();
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(searchInfo, sortField, sortDir, keyword);

            var ret = items.GetPage(request.Page, request.PageSize);

            return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        }

        private List<ReportCustModel> ListRaw(ReportCustModel.SearchModel searchInfo, string sortField = "TotalSales", SortDirection sortDir = SortDirection.Descending, string keyword = null)
        {
            var items = ReportMgr.ReportCust(this, searchInfo.FromDate, searchInfo.ToDate, searchInfo.GroupIds, keyword, searchInfo.CategoryIds, searchInfo.ProductIds);

            #region Sorting

            var asc = sortDir == SortDirection.Ascending;            
            switch (sortField)
            {
                case "Id":
                    items = (asc ? items.OrderBy(x => x.Id) : items.OrderByDescending(x => x.Id)).ToList();
                    break;
                case "Name":
                    items = (asc ? items.OrderBy(x => x.Name) : items.OrderByDescending(x => x.Name)).ToList();
                    break;
                case "DeliverAddress":
                    items = (asc ? items.OrderBy(x => x.DeliverAddress) : items.OrderByDescending(x => x.DeliverAddress)).ToList();
                    break;
                case "Email":
                    items = (asc ? items.OrderBy(x => x.Email) : items.OrderByDescending(x => x.Email)).ToList();
                    break;
                case "CanceledCount":
                    items = (asc ? items.OrderBy(x => x.CanceledCount) : items.OrderByDescending(x => x.CanceledCount)).ToList();
                    break;
                case "SentCount":
                    items = (asc ? items.OrderBy(x => x.SentCount) : items.OrderByDescending(x => x.SentCount)).ToList();
                    break;
                case "NewCount":
                    items = (asc ? items.OrderBy(x => x.NewCount) : items.OrderByDescending(x => x.NewCount)).ToList();
                    break;
                case "CreditCount":
                    items = (asc ? items.OrderBy(x => x.CreditCount) : items.OrderByDescending(x => x.CreditCount)).ToList();
                    break;
                case "TotalSales":
                    items = (asc ? items.OrderBy(x => x.TotalSales) : items.OrderByDescending(x => x.TotalSales)).ToList();
                    break;
            }

            #endregion

            return items;
        }

        #endregion

        #region EditCust

        [ValidateInput(false)]
        public ActionResult EditCust(int id, string mode, string lang)
        {
            return RedirectToAction("Input", "Customer", new {id, mode, lang});
        }

        #endregion

        #region Export

        public ActionResult Export(ReportCustModel.SearchModel searchInfo, string textsearch)
        {
            var fileName = "ReportCust-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
            var list = ListRaw(searchInfo, keyword: textsearch);
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            ExportHelper.ToExcel(list, ref workbook, string.Format("{0} - {1}", searchInfo.FromDate ?? new ODateTime(DateTime.MinValue), searchInfo.ToDate ?? new ODateTime(DateTime.Now)), list.SafeCount() < 500, 
                new[] { "Id", "Name", "CreatedDate", "Email", "DeliverAddress", "BillingAddress", "CompanyInfo", "NewCount", "SentCount", "CreditCount", "CanceledCount", "TotalSales.Value" },
                null, null, (workbk, sheet, cell) =>
                {
                    if (cell.ColumnIndex < 7) return;
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                });

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion
    } 
}