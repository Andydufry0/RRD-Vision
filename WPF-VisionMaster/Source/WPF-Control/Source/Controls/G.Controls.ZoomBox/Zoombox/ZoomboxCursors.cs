
using System.Windows.Input;

namespace G.Controls.ZoomBox
{
    public class ZoomboxCursors
    {
        // RRD 定制：缩放状态不再使用框架内置放大镜光标（Zoom.cur/ZoomRelative.cur），
        // 改为系统正常箭头。仅改光标形状，缩放交互（修饰键、滚轮、拖拽）不变。
        // 原 .cur 资源保留在程序集内，如需恢复放大镜，还原本文件即可。

        #region Zoom Static Property

        public static Cursor Zoom
        {
            get
            {
                return _zoom;
            }
        }

        private static readonly Cursor _zoom = Cursors.Arrow;

        #endregion

        #region ZoomRelative Static Property

        public static Cursor ZoomRelative
        {
            get
            {
                return _zoomRelative;
            }
        }

        private static readonly Cursor _zoomRelative = Cursors.Arrow;

        #endregion
    }
}
