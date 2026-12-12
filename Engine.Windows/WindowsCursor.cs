using System;
using System.Drawing;

namespace Engine.Windows
{
    using SystemCursor = System.Windows.Forms.Cursor;

    /// <summary>
    /// Game cursor
    /// </summary>
    public static class WindowsCursor
    {
        /// <summary>
        /// Times Cursor.Hide() were called
        /// </summary>
        private static int hideCount = 0;
        /// <summary>
        /// Dispatches an action to the UI thread
        /// </summary>
        private static Action<Action> uiMarshal = null;
        /// <summary>
        /// UI thread id
        /// </summary>
        private static int uiThreadId = -1;

        /// <summary>
        /// Registers the UI thread dispatcher so cursor show/hide are marshaled to the UI thread
        /// </summary>
        /// <param name="marshal">Invokes the given action on the UI thread</param>
        public static void RegisterUIThread(Action<Action> marshal)
        {
            uiMarshal = marshal;
            uiThreadId = Environment.CurrentManagedThreadId;
        }
        private static void Run(Action action)
        {
            if (uiMarshal != null && Environment.CurrentManagedThreadId != uiThreadId)
            {
                uiMarshal(action);
            }
            else
            {
                action();
            }
        }

        /// <summary>
        /// Mouse screen position
        /// </summary>
        public static Point ScreenPosition
        {
            get
            {
                var p = SystemCursor.Position;

                return new Point(p.X, p.Y);
            }
            set
            {
                var p = new Point(value.X, value.Y);

                SystemCursor.Position = p;
            }
        }

        /// <summary>
        /// Shows the cursor
        /// </summary>
        public static void Show()
        {
            Run(() =>
            {
                for (int i = 0; i < hideCount; i++)
                {
                    SystemCursor.Show();
                }

                hideCount = 0;
            });
        }
        /// <summary>
        /// Hides the cursor
        /// </summary>
        public static void Hide()
        {
            Run(() =>
            {
                SystemCursor.Hide();

                hideCount++;
            });
        }
    }
}
