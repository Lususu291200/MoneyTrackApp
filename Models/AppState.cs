using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// アプリ全体で共通して使用する状態を保持するシングルトン。
    /// </summary>
    public sealed class AppState
    {
        #region Singleton

        /// <summary>
        /// AppState の唯一のインスタンスを取得する。
        /// </summary>
        public static AppState Instance => _instance.Value;

        private static readonly Lazy<AppState> _instance = new Lazy<AppState>(() => new AppState());

        /// <summary>
        /// 外部からのインスタンス化を禁止するためのプライベートコンストラクタ。
        /// </summary>
        private AppState()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// 現在表示している月を表す。
        /// 月単位の画面切り替えに使用される。
        /// </summary>
        public DateTime CurrentMonth { get; set; }

        /// <summary>
        /// 全月表示モードかどうかを表す。
        /// true の場合は全期間の取引を対象に表示・集計する。
        /// </summary>
        public bool IsDisplayAllMonth { get; set; } = false;

        #endregion
    }
}