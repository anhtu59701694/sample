using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Web.Mvc;
using Claw.Modules.Eshop.Models;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using System.Text;
using Quartz;
using Claw.Modules.Eshop.DAL;

namespace Claw.Modules.Eshop.Report
{
    internal static class ModExtensions
    {
        #region GetSafe
        public static TVal GetSafe<TKey, TVal>(this IDictionary<TKey, TVal> dictionary, TKey key, TVal defVal)
        {
            if (dictionary == null) return defVal;

            TVal oVal;

            if (dictionary.TryGetValue(key, out oVal)) return oVal;
            return defVal;
        } 
        #endregion

        #region ToDayOffset
        public static int ToDayOffset(this DayOfWeek value)
        {
            switch (value)
            {
                case DayOfWeek.Sunday:
                    return 0;
                case DayOfWeek.Monday:
                    return 1;
                case DayOfWeek.Tuesday:
                    return 2;
                case DayOfWeek.Wednesday:
                    return 3;
                case DayOfWeek.Thursday:
                    return 4;
                case DayOfWeek.Friday:
                    return 5;
                case DayOfWeek.Saturday:
                    return 6;
                default:
                    throw new InvalidOperationException();
            }
        } 
        #endregion

        #region SaveOrUpdate
        public static bool SaveOrUpdate<T>(IDB db, List<T> objects)
        {
            if (db == null || objects == null) return false;

            var session = GetSession(db);
            var trans = session.BeginTransaction();

            try
            {
                session.SetBatchSize(100);
                objects.Action(x => session.SaveOrUpdate(x));
                trans.Commit();

                return true;
            }
            catch (Exception err)
            {
                trans.Rollback();
                return false;
            }
        } 
        #endregion

        #region GetSession
        public static NHibernate.ISession GetSession(IDB db)
        {
            if (db == null || db.DataService == null) return null;

            return ((Claw.Core.DAL.DataService)db.DataService).Session;
        } 
        #endregion

        #region ToDictionarySafe

        public static Dictionary<TKey, List<TVal>> ToDictionarySafe<T, TKey, TVal>(this IEnumerable<T> list,
            Func<T, TKey> keySelector, Func<T, TVal> valSelector)
        {
            var ret = new Dictionary<TKey, List<TVal>>();

            foreach (var itm in list)
            {
                List<TVal> oVal;
                var key = keySelector(itm);
                if (ret.TryGetValue(key, out oVal)) oVal.Add(valSelector(itm));
                else ret.Add(key, oVal = new List<TVal>() {valSelector(itm)});
            }

            return ret;
        }

        #endregion

        #region HtmlEncodeKeyword

        public static string HtmlEncodeKeyword(this string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            const string aX0 = "æåäàáạảãâầấậẩẫăằắặẳẵÆÅÄÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴ";
            const string eX0 = "èéẹẻẽêềếệểễÈÉẸẺẼÊỀẾỆỂỄ";
            const string iX0 = "ìíịỉĩÌÍỊỈĨ";
            const string oX0 = "øöòóọỏõôồốộổỗơờớợởỡØÖÓÒỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢ";
            const string uX0 = "ùúụủũưừứựửữÚÙỦŨỤƯỨỪỬỮỰ";
            const string yX0 = "ỳýỵỷỹÝỲỶỸỴ";
            const string dX0 = "đðĐÐ";
            const string nX0 = "ñÑ";

            const string aX1 = "&aelig; &aring; &auml; &agrave; &aacute; ạ ả &atilde; &acirc; ầ ấ ậ ẩ ẫ ă ằ ắ ặ ẳ ẵ &AElig; &Aring; &Auml; &Agrave; &Aacute; Ạ Ả &Atilde; &Acirc; Ầ Ấ Ậ Ẩ Ẫ Ă Ằ Ắ Ặ Ẳ Ẵ";
            const string eX1 = "&egrave; &eacute; ẹ ẻ ẽ &ecirc; ề ế ệ ể ễ &Egrave; &Eacute; Ẹ Ẻ Ẽ &Ecirc; Ề Ế Ệ Ể Ễ";
            const string iX1 = "&igrave; &iacute; ị ỉ ĩ &Igrave; &Iacute; Ị Ỉ Ĩ";
            const string oX1 = "&oslash; &ouml; &ograve; &oacute; ọ ỏ &otilde; &ocirc; ồ ố ộ ổ ỗ ơ ờ ớ ợ ở ỡ &Oslash; &Ouml; &Oacute; &Ograve; Ỏ &Otilde; Ọ &Ocirc; Ố Ồ Ổ Ỗ Ộ Ơ Ớ Ờ Ở Ỡ Ợ";
            const string uX1 = "&ugrave; &uacute; ụ ủ ũ ư ừ ứ ự ử ữ &Uacute; &Ugrave; Ủ Ũ Ụ Ư Ứ Ừ Ử Ữ Ự";
            const string yX1 = "ỳ &yacute; ỵ ỷ ỹ &Yacute; Ỳ Ỷ Ỹ Ỵ";
            const string dX1 = "đ &eth; Đ &ETH;";
            const string nX1 = "&ntilde; &Ntilde;";

            var aX2 = aX1.Split(new[] { ' ' });
            var eX2 = eX1.Split(new[] { ' ' });
            var iX2 = iX1.Split(new[] { ' ' });
            var oX2 = oX1.Split(new[] { ' ' });
            var uX2 = uX1.Split(new[] { ' ' });
            var yX2 = yX1.Split(new[] { ' ' });
            var dX2 = dX1.Split(new[] { ' ' });
            var nX2 = nX1.Split(new[] { ' ' });

            var dic = new Dictionary<string, string[]>() { { aX0, aX2 }, { eX0, eX2 }, { iX0, iX2 }, { oX0, oX2 }, { uX0, uX2 }, { yX0, yX2 }, { dX0, dX2 }, { nX0, nX2 } };
            var ret = new StringBuilder();

            foreach (var c in value.Trim())
            {
                var found = false;
                foreach (var itm in dic)
                {
                    var idx = itm.Key.IndexOf(c);
                    if (idx != -1)
                    {
                        found = true;
                        ret.Append(itm.Value[idx]);
                        break;
                    }
                }
                if (!found) ret.Append(c);
            }

            return ret.ToString();
        }

        #endregion

        #region GetDisplayName

        public static string GetDisplayName<TMod, TProp>(this TMod model, Expression<Func<TMod, TProp>> expression)
        {
            var ret = Eshop.ModExtensions.GetDisplayName(expression);

            if (ret.IsNullOrEmpty() && Debugger.IsAttached) Debugger.Break();

            return ret;
        }

        #endregion

        #region ToStringSafe
        public static string ToStringSafe(this object obj, string emptyVal)
        {
            var ret = obj == null ? null : obj.ToString();
            return string.IsNullOrEmpty(ret) ? emptyVal : ret;
        } 
        #endregion

        #region NullIf

        public static int? NullIf(this int value, Predicate<int> cond)
        {
            return cond(value) ? (int?)null : value;
        }

        public static decimal? NullIf(this decimal value, Predicate<decimal> cond)
        {
            return cond(value) ? (decimal?)null : value;
        }

        #endregion

        #region ToOMoney

        public static OMoney ToOMoney(this float? value, bool notNull)
        {
            if (value == null) return notNull ? new OMoney() : null;
            else return new OMoney(value.Value);
        }
        #endregion

        #region IsNullOrZero
        public static bool IsNullOrZero(this OMoneyMc value)
        {
            return value == null || value.Value == null || value.Value == 0.0m;
        }
        public static bool IsNullOrZero(this OMoney value)
        {
            return value == null || value.Value == null || value.Value == 0.0m;
        }

        public static bool IsNullOrZero(this int? value)
        {
            return value == null || value.Value == 0;
        }

        #endregion
    }
}
