using System;

namespace GlassWarehouseSystem.ViewModels
{
    /// <summary>
    /// 历史物料查询专用视图模型（严格对接 HistoryMaterial 与 Orders 联查）
    /// </summary>
    public class QueryMaterialViewModel
    {
        // ==========================================
        // 1. UI 辅助字段
        // ==========================================
        public int RowNo { get; set; }        // 行号
        public int Quantity { get; set; } = 1; // 数量


        // ==========================================
        // 2. 100% 对接 HistoryMaterial 历史表的字段
        // ==========================================

        /// <summary>对应 Column("HistoryID") 的 Id</summary>
        public int HistoryID { get; set; }

        public string GlassID { get; set; } = string.Empty;

        public string? OrderID { get; set; }

        public string? OrderName { get; set; }

        public string? ProductName { get; set; }

        public float Length { get; set; }

        public float Width { get; set; }

        public float Thickness { get; set; }

        public int? Status { get; set; }

        public bool? IsDamaged { get; set; }

        /// <summary>对应 Column("CurrentCage") 的 CageCode</summary>
        public string? CurrentCage { get; set; }

        /// <summary>对应 Column("CurrentLayer") 的 LayerNo</summary>
        public int? CurrentLayer { get; set; }

        public int SlotNo { get; set; }

        public DateTime InboundTime { get; set; }    // 设为不可空，方便前端排序/筛选

        public DateTime? OutboundTime { get; set; }

        public DateTime? ArchiveTime { get; set; }

        public string? OutboundBatchNo { get; set; }

        public string? GroupID { get; set; }

        public string? ErrorMessage { get; set; }


        // ==========================================
        // 3. 对应 Orders 表联查出来的真实字段
        // ==========================================

        /// <summary>订单表自增Id (订序)</summary>
        public int SequenceID { get; set; }

        /// <summary>来自 Orders 表的真实客户名称</summary>
        public string? CustomerName { get; set; }

        /// <summary>来自 Orders 表的真实订单号</summary>
        public string? OrderNo { get; set; }

        /// <summary>来自 Orders 表的真实流程卡号</summary>
        public string? FlowCardNo { get; set; }
    }
}