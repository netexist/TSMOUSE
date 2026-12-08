using System;
using System.Threading;
using System.Windows.Forms;

namespace TsMouse
{
  internal static class Program
  {
    [STAThread]
    private static void Main()
    {
      bool created;
      using (Mutex mutex = new Mutex(true, AppInfo.MutexName, out created))
      {
        if (!created)
        {
          ActivateExisting();
          return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
        {
          MessageBox.Show(
            "程序遇到异常：\n" + e.Exception.Message,
            AppInfo.Name,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
        };

        Theme.Init();
        Application.Run(new MainForm());
      }
    }

    /// <summary>重复启动时把已经打开的窗口拉到前台。</summary>
    private static void ActivateExisting()
    {
      IntPtr hwnd = Native.FindWindow(null, AppInfo.WindowTitle);
      if (hwnd != IntPtr.Zero)
      {
        Native.ShowWindow(hwnd, Native.SW_RESTORE);
        Native.SetForegroundWindow(hwnd);
      }
      else
      {
        MessageBox.Show(
          "TSMOUSE 已经在运行。",
          AppInfo.Name,
          MessageBoxButtons.OK,
          MessageBoxIcon.Information);
      }
    }
  }
}
