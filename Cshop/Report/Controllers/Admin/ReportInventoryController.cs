using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Mvc;
using System.Linq;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.UI;
using System.Web.UI.WebControls;
using AutoMapper;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportInventoryController : BaseController
    {
        #region ReportInventoryController
        public ReportInventoryController(IDataService ds) :
            base(ds)
        {
        }
        static ReportInventoryController()
        {
            QParam.AddTrivialArgs("dropshipcateid", "dropship");

        }
        #endregion

        #region Index
        [ValidateInput(false)]
        public ActionResult Index(ReportInventoryModel.SearchModel searchForm, string lang, string mode)
        {
            ViewBag.Settings = GetSettings();

            searchForm = searchForm ?? new ReportInventoryModel.SearchModel();

            ViewBag.SearchInfo = searchForm;
            ViewBag.Statuses = StatusMgr.GetAll(this, 0);
            ViewBag.Categories = Mapper.Map<List<Domain.Category>, List<CategoryModel>>(CategoryMgr.GetAllDom(this));
            ViewBag.Manufactureres = Product.DAL.ManufacturerMgr.GetAll(this, 0);
            ViewBag.Suppliers = SupplierMgr.GetAll(this);

            return ClawView("Admin/ReportInventoriesIndex.cshtml");
        }
        #endregion

        #region EditProduct

        [ValidateInput(false)]
        public ActionResult EditProduct(int id, string mode, string lang)
        {
            return RedirectToAction("Input", "Product", new { id, mode, lang });
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request, ReportInventoryModel.SearchModel searchForm)
        {
            TrimReq(request);

            int totalRows;
            string sortField = "Id";
            var sortDir = SortDirection.Descending;
            var productId = GetParam<int?>("productId");
            var dropshipCateId = GetParam<int?>("dropshipCateId");

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(searchForm, request.Page, request.PageSize, out totalRows, sortDir, sortField, productId, dropshipCateId, false);

            return Json(new DataSourceResult() { Data = items, Total = totalRows });
        }

        List<ReportInventoryModel> ListRaw(ReportInventoryModel.SearchModel searchForm, int page, int pageSize,
            out int totalRows, SortDirection sortDir = SortDirection.Ascending, string sortField = "Name", int? productId = null, int? dropshipCateId = null, bool export = false)
        {
            searchForm = searchForm ?? new ReportInventoryModel.SearchModel();

            return ReportMgr.ReportInventory(this, LanguageMgr.FocusLangCode, null, searchForm.StatusId, searchForm.ManufacturerId,
                null, null, null, searchForm.ReportVariant ?? false, page, pageSize, out totalRows,
                sortDir, sortField, searchForm.CategoryIds, searchForm.ProductIds, productId, productId == null, searchForm.QtyFrom, searchForm.QtyTo, searchForm.DropShip, dropshipCateId, searchForm.SupplierId, export, searchForm.IsAassortment, searchForm.AassortmentReach);
        }

        #endregion

        #region Export

        public ActionResult Export(ReportInventoryModel.SearchModel searchForm, int? productId = null, int? dropshipCateId = null)
        {
            int totalRows;
            var fileName = "Inventory-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
            var fields = new[] { "Id", "SKU", "Name", "CostPrice.Value", "PriceInc.Value", "Quantity", "Total.Value", "Location", "SupplierName", "ManufacturerName", "StatusName", "VisibleWeb", "VisiblePos", "LastQtyLog" };
            var list = ListRaw(searchForm, 1, int.MaxValue, out totalRows, productId: productId, dropshipCateId: dropshipCateId, export: true);
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            var sumInfos = list.Where(x => x.Id == 0).ToList();
            var nColsAdd = 0;

            if (SettingsBiz.GetSettings().Hidden.SafeInvokeProperty<bool>("Storage2Enabled"))
            { fields = fields.ToList().SafeProp(m => { m.InsertRange(6, new[] { "Quantity1", "Quantity2" }); return m; }).ToArray(); nColsAdd += 2; }

            if (searchForm.IsAassortment == true)
            { fields = fields.ToList().SafeProp(m => { m.InsertRange(6, new[] { "AassortmentThreshold" }); return m; }).ToArray(); nColsAdd++; }

            Action<HSSFWorkbook, ISheet, ICell> filter = (workbk, sheet, cell) =>
            {
                if (cell.ColumnIndex < 3 || cell.ColumnIndex > 6 + nColsAdd) return;
                if (numStyle == null)
                {
                    numStyle = workbk.CreateCellStyle();
                    numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                    numStyle.Alignment = HorizontalAlignment.Right;
                }
                cell.CellStyle = numStyle;
                cell.SetCellType(CellType.Numeric);
            };

            Action<HSSFWorkbook, ISheet, IRow[], IRow[]> fcustom1 = (workbk, sheet, topRows, bottomRows) =>
            {
                for (int i = 0; i < bottomRows.Length; i++)
                {
                    var css = bottomRows[i].Cells[0].CellStyle;
                    var font = css.GetFont(workbk);
                    font.Boldweight = (short) FontBoldWeight.Bold;
                    font.Color = NPOI.HSSF.Util.HSSFColor.Grey80Percent.Index;
                    css.Alignment = HorizontalAlignment.Right;
                    sheet.AddMergedRegion(new CellRangeAddress(bottomRows[i].RowNum, bottomRows[i].RowNum, 0, 5 + nColsAdd));
                    if (i != 0) css.FillPattern = FillPattern.NoFill;
                }

                for (int i = 0; i < sumInfos.Count; i++)
                {
                    if (i != 0) continue;
                    var cols = bottomRows[i].Cells;
                    cols[0].SetCellValue(Report.StringTable.RptTotal);
                    cols[6 + nColsAdd].SetCellValue(sumInfos[i].Total.Value.ToExcelNumber());
                }
            };

            Action<HSSFWorkbook, ISheet, IRow[], IRow[]> fcustom2 = (workbk, sheet, topRows, bottomRows) =>
            {
                for (int i = 0; i < bottomRows.Length; i++)
                {
                    var css = bottomRows[i].Cells[0].CellStyle;
                    var font = css.GetFont(workbk);
                    font.Boldweight = (short)FontBoldWeight.Bold;
                    font.Color = NPOI.HSSF.Util.HSSFColor.Grey80Percent.Index;
                    css.Alignment = HorizontalAlignment.Right;
                    sheet.AddMergedRegion(new CellRangeAddress(bottomRows[i].RowNum, bottomRows[i].RowNum, 0, 5 + nColsAdd));
                    if (i != 0) css.FillPattern = FillPattern.NoFill;
                }

                for (int i = 0; i < sumInfos.Count; i++)
                {                      
                    if (i != 1) continue;
                    var cols = bottomRows[0].Cells;
                    cols[0].SetCellValue(Report.StringTable.RptTotal);
                    cols[6 + nColsAdd].SetCellValue(sumInfos[i].Total.Value.ToExcelNumber());
                }
            };

            var backOrderTxt = $" ({StringTable.Backorder})";
            var list1 = list.Where(x => x.Id != 0 && x.Quantity >= 0).ToList();
            ExportHelper.ToExcel(list1, ref workbook, StringTable.Products, list1.SafeCount() < 500, fields, null, null, filter, 0, 1, fcustom1);

            var list2 = list.Where(x => x.Id != 0 && x.Quantity < 0).ToList();
            ExportHelper.ToExcel(list2, ref workbook, StringTable.Products + backOrderTxt, list2.SafeCount() < 500, fields, null, null, filter, 0, 1, fcustom2);

            searchForm.ReportVariant = true;

            sumInfos.Clear();
            list = ListRaw(searchForm, 1, int.MaxValue, out totalRows, export: true);
            sumInfos.AddRange(list.Where(x => x.Id == 0));
            list1 = list.Where(x => x.Id != 0 && x.Quantity >= 0).ToList();

            ExportHelper.ToExcel(list1, ref workbook, StringTable.Variants, list1.SafeCount() < 500, fields, null, null, filter, 0, 1, fcustom1);

            list2 = list.Where(x => x.Id != 0 && x.Quantity < 0).ToList();
            ExportHelper.ToExcel(list2, ref workbook, StringTable.Variants + backOrderTxt, list2.SafeCount() < 500, fields, null, null, filter, 0, 1, fcustom2);

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion
    }
}