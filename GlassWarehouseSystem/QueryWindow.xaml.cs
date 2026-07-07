using GlassWarehouseSystem.Data;
using GlassWarehouseSystem.Models; // 确保引入了 HistoryMaterial 所在的命名空间
using GlassWarehouseSystem.Services;
using GlassWarehouseSystem.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace GlassWarehouseSystem
{
    public partial class QueryWindow : Window
    {
        // 缓存键名修改为历史数据键名
        private const string ALL_PLANS_CACHE_KEY = "QueryData:HistoryMaterial";

        public QueryWindow()
        {
            InitializeComponent();
            btnQuery.Click += BtnQuery_Click;
            btnClear.Click += BtnClear_Click;
        }

        private void BtnQuery_Click(object sender, RoutedEventArgs e)
        {
            // 1. 获取输入
            string inputFlowCard = txtFlowCardNo.Text.Trim();
            string inputOrderNo = txtOrderNo.Text.Trim();
            string inputClient = txtClientName.Text.Trim();
            string inputProduct = txtProductName.Text.Trim();

            string inputOrderIndex = txtOrderIndex.Text.Trim(); // 订序
            string inputGlassID = txtGlassID.Text.Trim();       // 小片ID
            string inputStatus = txtStatus.Text.Trim();         // 新增：物料状态

            string startLenStr = txtLengthStart.Text.Trim();
            string endLenStr = txtLengthEnd.Text.Trim();
            string startWidStr = txtWidthStart.Text.Trim();
            string endWidStr = txtWidthEnd.Text.Trim();

            float? searchStartLen = float.TryParse(startLenStr, out float sL) ? sL : (float?)null;
            float? searchEndLen = float.TryParse(endLenStr, out float eL) ? eL : (float?)null;
            float? searchStartWid = float.TryParse(startWidStr, out float sW) ? sW : (float?)null;
            float? searchEndWid = float.TryParse(endWidStr, out float eW) ? eW : (float?)null;

            DateTime? startDate = dtStart.SelectedDate?.Date;   // 开始日期
            DateTime? endDate = dtEnd.SelectedDate?.Date;       // 结束日期

            try
            {
                // 强制不看缓存，直接扫库
                var allPlans = CacheQueryService.GetCachedData<QueryMaterialViewModel>(
                    ALL_PLANS_CACHE_KEY,
                    () =>
                    {
                        using (var db = new WarehouseDbContext())
                        {
                            // 【核心改动】：从未来的物料历史表 (materialshistory) 联查 订单表 (orders)
                            return (from h in db.Set<HistoryMaterial>().AsNoTracking()
                                    join o in db.Orders.AsNoTracking() on h.OrderID equals o.OrderID
                                    orderby o.Id ascending
                                    select new QueryMaterialViewModel
                                    {
                                        // 将历史表(h)的属性正确赋给新的 ViewModel 字段
                                        HistoryID = h.Id,                   // HistoryMaterial模型中Id映射到了HistoryID
                                        GlassID = h.GlassID,
                                        OrderID = h.OrderID,
                                        OrderName = h.OrderName,
                                        ProductName = h.ProductName,
                                        Length = (float)h.Length,
                                        Width = (float)h.Width,
                                        Thickness = (float)h.Thickness,
                                        Status = h.Status,
                                        CurrentCage = h.CageCode,           // HistoryMaterial模型中CageCode映射到了CurrentCage
                                        CurrentLayer = h.LayerNo,           // HistoryMaterial模型中LayerNo映射到了CurrentLayer
                                        SlotNo = h.SlotNo ?? 0,
                                        GroupID = h.GroupID,

                                        // 订单表(o)联查字段
                                        CustomerName = o.CustomerName,
                                        OrderNo = o.OrderNo,
                                        FlowCardNo = o.FlowCardNo,
                                        SequenceID = o.Id,
                                        InboundTime = h.InboundTime ?? DateTime.Now
                                    }
                                    ).ToList();
                        }
                    },
                    TimeSpan.FromMinutes(10),
                    tryRedisFirst: false
                );

                // 2. 内存筛选
                IEnumerable<QueryMaterialViewModel> filtered = allPlans;

                if (!string.IsNullOrWhiteSpace(inputFlowCard))
                    filtered = filtered.Where(x => x.FlowCardNo != null && x.FlowCardNo.Contains(inputFlowCard, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(inputOrderNo))
                    filtered = filtered.Where(x => x.OrderNo != null && x.OrderNo.Contains(inputOrderNo, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(inputClient))
                    filtered = filtered.Where(x => x.CustomerName != null && x.CustomerName.Contains(inputClient, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(inputProduct))
                    filtered = filtered.Where(x => x.ProductName != null && x.ProductName.Contains(inputProduct, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(inputGlassID))
                    filtered = filtered.Where(x => x.GlassID != null && x.GlassID.Contains(inputGlassID, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(inputOrderIndex))
                    filtered = filtered.Where(x => x.SequenceID != null && x.SequenceID.ToString().Contains(inputOrderIndex));

                // 新增：状态过滤（保持与订序一致的字符串模糊匹配风格）
                if (!string.IsNullOrWhiteSpace(inputStatus))
                    filtered = filtered.Where(x => x.Status != null && x.Status.ToString().Contains(inputStatus));

                // 数值范围搜索
                if (searchStartLen.HasValue) filtered = filtered.Where(x => x.Length >= searchStartLen.Value);
                if (searchEndLen.HasValue) filtered = filtered.Where(x => x.Length <= searchEndLen.Value);
                if (searchStartWid.HasValue) filtered = filtered.Where(x => x.Width >= searchStartWid.Value);
                if (searchEndWid.HasValue) filtered = filtered.Where(x => x.Width <= searchEndWid.Value);

                // 时间筛选
                if (dtStart.SelectedDate.HasValue && dtStart.SelectedDate.Value.Date != DateTime.Now.Date)
                {
                    filtered = filtered.Where(x => x.InboundTime.Date >= startDate.Value);
                }
                if (dtEnd.SelectedDate.HasValue && dtEnd.SelectedDate.Value.Date != DateTime.Now.Date)
                {
                    filtered = filtered.Where(x => x.InboundTime.Date <= endDate.Value);
                }

                // 3. 渲染 UI
                var finalResult = filtered.Select((item, index) => { item.RowNo = index + 1; return item; }).ToList();
                dgMaterial.ItemsSource = finalResult;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"数据库拉取失败: {ex.Message}");
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            txtFlowCardNo.Clear();
            txtOrderNo.Clear();
            txtClientName.Clear();
            txtProductName.Clear();
            txtOrderIndex.Clear();
            txtLengthStart.Clear();
            txtLengthEnd.Clear();
            txtWidthStart.Clear();
            txtWidthEnd.Clear();
            txtGlassID.Clear();
            txtStatus.Clear();     // 新增：清理状态文本框

            dtStart.SelectedDate = DateTime.Now;
            dtEnd.SelectedDate = DateTime.Now;

            dgMaterial.ItemsSource = null;

            // 清理缓存
            RedisHelper.Db.KeyDelete(ALL_PLANS_CACHE_KEY);
        }
    }
}