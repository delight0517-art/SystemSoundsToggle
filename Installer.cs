using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SystemSoundsToggleInstaller
{
    static class Program
    {
        public const string AppName = "SystemSoundsToggle";
        public const string AppDisplayName = "시스템 사운드 음소거 (SystemSoundsToggle)";
        public const string AppVersion = "1.1.0";
        public const string Publisher = "delight0517-art";
        public const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SystemSoundsToggle";

        public static string InstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    AppName
                );
            }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool isUninstall = args.Length > 0 &&
                string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase);

            Application.Run(new SetupForm(isUninstall));
        }
    }

    public class SetupForm : Form
    {
        private Label _titleLabel;
        private Label _descLabel;
        private Button _primaryBtn;
        private Button _secondaryBtn;
        private bool _uninstallMode;

        public SetupForm(bool startInUninstall)
        {
            _uninstallMode = startInUninstall || Directory.Exists(Program.InstallDir) && File.Exists(Path.Combine(Program.InstallDir, "SystemSoundsToggle.exe"));
            InitializeUI(startInUninstall);
        }

        private void InitializeUI(bool explicitUninstall)
        {
            Text = Program.AppDisplayName + " 설치 관리자";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 220);
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.FromArgb(238, 240, 245);
            Font = new Font("Malgun Gothic", 9.5f);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _titleLabel = new Label
            {
                Location = new Point(24, 22),
                Size = new Size(372, 30),
                Font = new Font("Malgun Gothic", 13f, FontStyle.Bold),
                Text = explicitUninstall
                    ? "SystemSoundsToggle 제거"
                    : (_uninstallMode ? "이미 설치되어 있습니다" : "시스템 사운드 음소거 설치")
            };

            _descLabel = new Label
            {
                Location = new Point(24, 62),
                Size = new Size(372, 68),
                ForeColor = Color.FromArgb(185, 192, 208),
                Text = explicitUninstall
                    ? "바탕화면 바로가기, 시작 메뉴, 레지스트리 및 프로그램 파일을\n모두 깔끔하게 삭제합니다."
                    : (_uninstallMode
                        ? "현재 PC에 설치되어 있습니다.\n최신 버전으로 다시 설치(복구)하거나 완전히 제거할 수 있습니다."
                        : "Windows 시스템 사운드(알림음)만 원클릭으로 음소거/해제합니다.\n설치 후 바탕화면에 바로가기 아이콘이 생성됩니다.")
            };

            _primaryBtn = new Button
            {
                Location = new Point(24, 148),
                Size = new Size(180, 44),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Malgun Gothic", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _primaryBtn.FlatAppearance.BorderSize = 0;

            _secondaryBtn = new Button
            {
                Location = new Point(216, 148),
                Size = new Size(180, 44),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 51, 64),
                ForeColor = Color.FromArgb(225, 230, 240),
                Font = new Font("Malgun Gothic", 10f),
                Cursor = Cursors.Hand
            };
            _secondaryBtn.FlatAppearance.BorderSize = 0;

            if (explicitUninstall)
            {
                _primaryBtn.Text = "제거하기 (Uninstall)";
                _primaryBtn.BackColor = Color.FromArgb(214, 79, 79);
                _primaryBtn.ForeColor = Color.White;
                _primaryBtn.Click += (s, e) => RunUninstall();

                _secondaryBtn.Text = "취소";
                _secondaryBtn.Click += (s, e) => Close();
            }
            else if (_uninstallMode)
            {
                _primaryBtn.Text = "재설치 / 업데이트";
                _primaryBtn.BackColor = Color.FromArgb(46, 160, 108);
                _primaryBtn.ForeColor = Color.White;
                _primaryBtn.Click += (s, e) => RunInstall();

                _secondaryBtn.Text = "제거하기 (Uninstall)";
                _secondaryBtn.BackColor = Color.FromArgb(180, 62, 62);
                _secondaryBtn.ForeColor = Color.White;
                _secondaryBtn.Click += (s, e) => RunUninstall();
            }
            else
            {
                _primaryBtn.Text = "설치하기 (Install)";
                _primaryBtn.BackColor = Color.FromArgb(46, 160, 108);
                _primaryBtn.ForeColor = Color.White;
                _primaryBtn.Click += (s, e) => RunInstall();

                _secondaryBtn.Text = "닫기";
                _secondaryBtn.Click += (s, e) => Close();
            }

            Controls.Add(_titleLabel);
            Controls.Add(_descLabel);
            Controls.Add(_primaryBtn);
            Controls.Add(_secondaryBtn);
        }

        private void RunInstall()
        {
            try
            {
                KillRunningApp();

                string dir = Program.InstallDir;
                Directory.CreateDirectory(dir);

                ExtractResource("SystemSoundsToggle.exe", Path.Combine(dir, "SystemSoundsToggle.exe"));
                ExtractResource("icon_muted.ico", Path.Combine(dir, "icon_muted.ico"));
                ExtractResource("icon_unmuted.ico", Path.Combine(dir, "icon_unmuted.ico"));

                string selfExe = Application.ExecutablePath;
                string uninstallExe = Path.Combine(dir, "Uninstall.exe");
                if (!string.Equals(Path.GetFullPath(selfExe), Path.GetFullPath(uninstallExe), StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(selfExe, uninstallExe, true);
                }

                string targetExe = Path.Combine(dir, "SystemSoundsToggle.exe");
                string mutedIco = Path.Combine(dir, "icon_muted.ico");

                // Desktop shortcut
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "시스템 사운드 음소거.lnk"
                );
                CreateShortcut(desktopLnk, targetExe, dir, mutedIco + ",0", "Windows 시스템 사운드 원클릭 음소거", "");

                // Start Menu shortcuts
                string startMenuDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Program.AppName
                );
                Directory.CreateDirectory(startMenuDir);
                CreateShortcut(
                    Path.Combine(startMenuDir, "시스템 사운드 음소거.lnk"),
                    targetExe, dir, mutedIco + ",0",
                    "Windows 시스템 사운드 원클릭 음소거", ""
                );
                CreateShortcut(
                    Path.Combine(startMenuDir, "SystemSoundsToggle 제거.lnk"),
                    uninstallExe, dir, mutedIco + ",0",
                    "SystemSoundsToggle 제거", "--uninstall"
                );

                // Register in Windows Apps & Features (Add/Remove Programs)
                using (var key = Registry.CurrentUser.CreateSubKey(Program.UninstallRegKey))
                {
                    key.SetValue("DisplayName", Program.AppDisplayName);
                    key.SetValue("DisplayVersion", Program.AppVersion);
                    key.SetValue("Publisher", Program.Publisher);
                    key.SetValue("InstallLocation", dir);
                    key.SetValue("DisplayIcon", mutedIco);
                    key.SetValue("UninstallString", "\"" + uninstallExe + "\" --uninstall");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }

                MessageBox.Show(
                    "설치가 완료되었습니다!\n바탕화면의 [시스템 사운드 음소거] 아이콘을 클릭해 보세요.",
                    "설치 완료",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("설치 중 오류가 발생했습니다:\n" + ex.Message, "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RunUninstall()
        {
            try
            {
                KillRunningApp();

                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "시스템 사운드 음소거.lnk"
                );
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                string startMenuDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Program.AppName
                );
                if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

                Registry.CurrentUser.DeleteSubKeyTree(Program.UninstallRegKey, false);

                string dir = Program.InstallDir;
                if (Directory.Exists(dir))
                {
                    string selfExe = Path.GetFullPath(Application.ExecutablePath);
                    bool runningFromInstallDir = selfExe.StartsWith(Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase);

                    if (runningFromInstallDir)
                    {
                        var psi = new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 2 > nul & rmdir /s /q \"" + dir + "\"")
                        {
                            CreateNoWindow = true,
                            UseShellExecute = false,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };
                        Process.Start(psi);
                    }
                    else
                    {
                        Directory.Delete(dir, true);
                    }
                }

                MessageBox.Show(
                    "SystemSoundsToggle이(가) 완전히 제거되었습니다.",
                    "제거 완료",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("제거 중 오류가 발생했습니다:\n" + ex.Message, "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void KillRunningApp()
        {
            foreach (var p in Process.GetProcessesByName("SystemSoundsToggle"))
            {
                try { p.Kill(); p.WaitForExit(2000); } catch { }
            }
        }

        private static void ExtractResource(string resourceName, string outputPath)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null) throw new FileNotFoundException("Embedded resource not found: " + resourceName);
                using (var fs = File.Create(outputPath))
                {
                    stream.CopyTo(fs);
                }
            }
        }

        private static void CreateShortcut(string lnkPath, string targetPath, string workDir, string iconLoc, string desc, string args)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object sc = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type t = sc.GetType();
                t.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { targetPath });
                t.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { workDir });
                t.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { iconLoc });
                t.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { desc });
                if (!string.IsNullOrEmpty(args))
                {
                    t.InvokeMember("Arguments", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { args });
                }
                t.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, null);
            }
            finally
            {
                Marshal.ReleaseComObject(shell);
            }
        }
    }
}
