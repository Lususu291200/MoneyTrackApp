using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// アプリ全体で共通して使用する状態を保持するシングルトン。
    /// </summary>
    public sealed class AppState
    {
        // --- Singleton本体 ---
        private static readonly Lazy<AppState> _instance = new Lazy<AppState>(() => new AppState());
        public static AppState Instance => _instance.Value;

        // --- コンストラクタ（外部からのインスタンス化を禁止）---
        private AppState()
        {
        }

        // --- 共通状態 ---
        /// <summary>
        /// 現在表示している月
        /// </summary>
        public DateTime CurrentMonth { get; set; }

        /// <summary>
        /// 全月表示するか
        /// </summary>
        public bool IsDisplayAllMonth { get; set; } = false; 
    }
}
