using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 家計管理アプリで使用する「取引データ」を表すクラス。
    /// 各取引（支出・収入など）の日付、内容、分類、支払方法、金額を保持します。
    /// </summary>
    public class Transaction
    {
        /// <summary>
        /// 取引の日付を取得または設定します。
        /// 例: 2025年10月1日。
        /// </summary>
        public DateTime Date { get; set; } = DateTime.MinValue;

        /// <summary>
        /// 取引項目の名称を取得または設定します。
        /// 例: 「昼食」、「給料」、「電気代」など。
        /// </summary>
        public string ItemName { get; set; } = "";

        /// <summary>
        /// 取引のカテゴリ（費目）を取得または設定します。
        /// 例: 「食費」、「収入」、「光熱費」など。
        /// </summary>
        public string Category { get; set; } = "";

        /// <summary>
        /// 支払方法を取得または設定します。
        /// 例: 「現金」、「クレジットカード」、「銀行振込」など。
        /// </summary>
        public string PaymentMethod { get; set; } = "";

        /// <summary>
        /// 取引金額を取得または設定します。
        /// 支出の場合はマイナス、収入の場合はプラスで表現することもできます。
        /// </summary>
        public decimal Amount { get; set; }
    }
}
