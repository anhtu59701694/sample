using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using Claw.Core;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Models;

namespace Claw.Modules.Eshop.DAL
{
    public class OrderJobMgr : BaseMgr
    {
        private static Timer _timer = new Timer(DoJob, null, 1000, 1000);
        private static volatile bool _dirty = true, _running = false;
        private static DateTime _lastRun = DateTime.Now;

        #region DoJob

        public static void DoJob(object data)
        {
            var fEnable = typeof(DelayQueueMgr).GetField("Enable");

            if (fEnable != null && !((bool)fEnable.GetValue(null))) return;

            if (_running || (!_dirty && (DateTime.Now - _lastRun).TotalSeconds < 30)) return;

            _running = true;

            //LogErr(new Exception(string.Format($"OrderJobMgr:DoJob {_running}, {_dirty}, {_lastRun}")));

            try
            {
                IDB db = new SeparatedDb();
                var settings = Helper.SettingsBiz.GetSettings(false, db);
                var lst = settings.Hidden.PowerOffice ? new List<DelayQueue>(): db.DataService.GetAll<DelayQueue>();

                foreach (var itm in lst)
                {
                    try
                    {
                        var func = DelayQueueMgr.GetExecMethod(itm.Type);

                        if (func != null && Type.GetType(itm.Type) != typeof(OrderMgr))
                            func.Invoke(null, new object[] { db, itm });

                        db.DataService.Delete(itm);
                    }
                    catch (Exception err)
                    {
                        LogErr(err);
                    }
                }
            }
            catch (Exception er)
            {
                LogErr(er);
            }
            finally
            {
                _dirty = _running = false;
                _lastRun = DateTime.Now;
            }
        }

        #endregion

        #region DoDelayJob

        public static void DoDelayJob(IDB db, DelayQueue itm)
        {
            try
            {
                if (itm.RefId == 0)
                {
                    var request = new SimpleWorkerRequest("/", "", new StreamWriter(new MemoryStream()));
                    HttpContext.Current = new HttpContext(request);
                    var controller = new Controllers.Admin.ReportInvoiceController(db.DataService);
                    controller.ControllerContext = new ControllerContext(HttpContext.Current.Request.RequestContext, controller);
                    ClawContext.Current.InitRequestData();

                    db.GetSession().CreateSQLQuery(string.Format(@"
                        select A.Id 
                        from eshop.Orders A left join eshop.OrderRpts B on A.Id = B.Id 
                        where B.Id is null and A.OrderStatus in ({0}, {1})", OrderStatus.Sent.Val(), OrderStatus.Credit.Val()))
                    .List<int>().ToList().GetList(20, (ids) =>
                    {
                        ReportMgr.ReportInvoice(db, null, null, null, 1, int.MaxValue, out _, orderIds: ids.ToList()).Item1.ToList().Save(db);
                        return new int[0];
                    });
                }
                else
                {
                    db.GetSession().CreateSQLQuery(string.Format(@"

                        UPDATE eshop.MobiAppReports
		                SET [Value] = null, [Timestamp] = SYSDATETIME()
		                WHERE Year = {1} AND Month = {2}

		                UPDATE eshop.MobiAppReports
		                SET [Value] = null, [Timestamp] = SYSDATETIME()
		                WHERE Year = 1 AND Month = 1

		                UPDATE eshop.ProductSales
		                SET [Quantity] = null, [Orders] = null, [Timestamp] = SYSDATETIME()
		                WHERE Year = {1} AND Month = {2}

                    ", itm.RefId, itm.CreatedDate.Year, itm.CreatedDate.Month)).ExecuteUpdate();

                    if (db.DataService.GetObject<Domain.Order>(itm.RefId).SafeProp(m => m.OrderStatus.InList(OrderStatus.Sent, OrderStatus.Credit)) &&
                        db.DataService.GetObject<OrderRpt>(itm.RefId) == null)
                    {
                        var request = new SimpleWorkerRequest("/", "", new StreamWriter(new MemoryStream()));
                        HttpContext.Current = new HttpContext(request);
                        var controller = new Controllers.Admin.ReportInvoiceController(db.DataService);
                        controller.ControllerContext = new ControllerContext(HttpContext.Current.Request.RequestContext, controller);
                        ClawContext.Current.InitRequestData();

                        ReportMgr.ReportInvoice(db, null, null, null, 1, int.MaxValue, out _, orderIds: new[] { itm.RefId }.ToList()).Item1.ToList().Save(db);
                    }
                }
            }
            catch (Exception err)
            {
                LogErr(err, section: "OrderJobMgr:OrderJobMgr");
            }
        }

        #endregion
    }
}