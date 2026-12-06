using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace SystemSoundsToggle
{
    static class Program
    {
        private const string MutexName = "Global\\AntigravitySystemSoundsToggle_Action";
        private const uint SHCNE_UPDATEITEM = 0x00002000;
        private const uint SHCNF_PATHW = 0x0005;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, string dwItem1, string dwItem2);

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], "--gui", StringComparison.OrdinalIgnoreCase))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew) return;

                var st = AudioCore.GetSystemSoundsStatus();
                bool nextMute = !st.IsMuted;
                AudioCore.SetSystemSoundsMute(nextMute);

                UpdateDesktopShortcutIcon(nextMute);
            }
        }

        private static void UpdateDesktopShortcutIcon(bool isMuted)
        {
            try
            {
                string appDir = AppDomain.CurrentDomain.BaseDirectory;
                string iconPath = Path.Combine(appDir, isMuted ? "icon_muted.ico" : "icon_unmuted.ico");
                if (!File.Exists(iconPath)) return;

                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string lnkPath = Path.Combine(desktop, "시스템 사운드 음소거.lnk");
                if (!File.Exists(lnkPath)) return;

                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;

                object shell = Activator.CreateInstance(shellType);
                try
                {
                    object shortcut = shellType.InvokeMember(
                        "CreateShortcut",
                        System.Reflection.BindingFlags.InvokeMethod,
                        null,
                        shell,
                        new object[] { lnkPath }
                    );

                    Type scType = shortcut.GetType();
                    scType.InvokeMember(
                        "IconLocation",
                        System.Reflection.BindingFlags.SetProperty,
                        null,
                        shortcut,
                        new object[] { iconPath + ",0" }
                    );
                    scType.InvokeMember(
                        "Description",
                        System.Reflection.BindingFlags.SetProperty,
                        null,
                        shortcut,
                        new object[] { isMuted ? "시스템 사운드: 음소거됨 (클릭하여 해제)" : "시스템 사운드: 켜짐 (클릭하여 음소거)" }
                    );
                    scType.InvokeMember(
                        "Save",
                        System.Reflection.BindingFlags.InvokeMethod,
                        null,
                        shortcut,
                        null
                    );
                }
                finally
                {
                    Marshal.ReleaseComObject(shell);
                }

                SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW, lnkPath, null);
            }
            catch { }
        }
    }
}
