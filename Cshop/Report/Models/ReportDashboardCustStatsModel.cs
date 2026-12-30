using System.Collections.Generic;

namespace Claw.Modules.Eshop.Models
{
    public class ReportDashboardCustStatsModel
    {
        #region GroupModel
        public class GroupModel
        {
            public int Id { get; set; }

            public string Name { get; set; }

            public int? Count { get; set; }
        }
        #endregion

        public int? Total { get; set; }

        public List<GroupModel> Groups { get; set; }
    }
}