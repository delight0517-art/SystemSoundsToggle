using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SystemSoundsToggle
{
    public class MainForm : Form
    {
        private Label _statusIcon;
        private Label _statusTitle;
        private Label _statusSub;
        private Button _toggleBtn;
        private CheckBox _keepLockedCheck;
        private Button _restoreAppsBtn;
        private Button _hideTrayBtn;
        private NotifyIcon _trayIcon;
        private Timer _pollTimer;
        private bool _targetMuted;
        private bool _allowClose;

        public MainForm()
        {
            InitializeUI();
            RefreshState();
        }

        private void InitializeUI()
        {
            Text = "시스템 사운드 음소거";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(360, 290);
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.FromArgb(238, 240, 245);
            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Regular);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            var card = new Panel
            {
                Location = new Point(16, 16),
                Size = new Size(328, 92),
                BackColor = Color.FromArgb(34, 37, 46)
            };

            _statusIcon = new Label
            {
                Location = new Point(14, 18),
                Size = new Size(56, 56),
                Font = new Font("Segoe UI Emoji", 26f),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "🔊"
            };

            _statusTitle = new Label
            {
                Location = new Point(76, 18),
                Size = new Size(236, 28),
                Font = new Font("Malgun Gothic", 12.5f, FontStyle.Bold),
                Text = "시스템 사운드 확인 중..."
            };

            _statusSub = new Label
            {
                Location = new Point(76, 48),
                Size = new Size(236, 24),
                ForeColor = Color.FromArgb(165, 172, 188),
                Font = new Font("Malgun Gothic", 9f),
                Text = "Windows 알림음 상태"
            };

            card.Controls.Add(_statusIcon);
            card.Controls.Add(_statusTitle);
            card.Controls.Add(_statusSub);

            _toggleBtn = new Button
            {
                Location = new Point(16, 122),
                Size = new Size(328, 48),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Malgun Gothic", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Text = "시스템 사운드 음소거"
            };
            _toggleBtn.FlatAppearance.BorderSize = 0;
            _toggleBtn.Click += (s, e) => ToggleMute();

            _keepLockedCheck = new CheckBox
            {
                Location = new Point(18, 182),
                Size = new Size(324, 24),
                ForeColor = Color.FromArgb(200, 206, 220),
                Text = "음소거 시 상태 자동 유지 (다른 앱이 켜는 것 방지)",
                Checked = true
            };

            _restoreAppsBtn = new Button
            {
                Location = new Point(16, 218),
                Size = new Size(160, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 51, 64),
                ForeColor = Color.FromArgb(225, 230, 240),
                Cursor = Cursors.Hand,
                Text = "모든 앱 소리 복구"
            };
            _restoreAppsBtn.FlatAppearance.BorderSize = 0;
            _restoreAppsBtn.Click += (s, e) =>
            {
                int count = AudioCore.RestoreAllOtherApps();
                MessageBox.Show(
                    count > 0
                        ? count + "개 앱의 음소거/볼륨을 복구했습니다."
                        : "음소거된 다른 앱이 없습니다.",
                    "앱 소리 복구",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            };

            _hideTrayBtn = new Button
            {
                Location = new Point(184, 218),
                Size = new Size(160, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 51, 64),
                ForeColor = Color.FromArgb(225, 230, 240),
                Cursor = Cursors.Hand,
                Text = "트레이로 숨기기"
            };
            _hideTrayBtn.FlatAppearance.BorderSize = 0;
            _hideTrayBtn.Click += (s, e) => HideToTray();

            var footer = new Label
            {
                Location = new Point(16, 262),
                Size = new Size(328, 18),
                ForeColor = Color.FromArgb(120, 128, 145),
                Font = new Font("Malgun Gothic", 8f),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "다른 앱 볼륨은 건드리지 않고 Windows 시스템 소리만 제어합니다."
            };

            Controls.Add(card);
            Controls.Add(_toggleBtn);
            Controls.Add(_keepLockedCheck);
            Controls.Add(_restoreAppsBtn);
            Controls.Add(_hideTrayBtn);
            Controls.Add(footer);

            var trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("창 열기", null, (s, e) => ShowFromTray());
            trayMenu.Items.Add("시스템 사운드 음소거 / 해제", null, (s, e) => ToggleMute());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("종료", null, (s, e) =>
            {
                _allowClose = true;
                Close();
            });

            _trayIcon = new NotifyIcon
            {
                Icon = Icon ?? SystemIcons.Application,
                Text = "시스템 사운드 음소거",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => ShowFromTray();

            _pollTimer = new Timer { Interval = 2000 };
            _pollTimer.Tick += (s, e) => OnPollTick();
            _pollTimer.Start();

            FormClosing += (s, e) =>
            {
                if (!_allowClose && e.CloseReason == CloseReason.UserClosing && _keepLockedCheck.Checked && _targetMuted)
                {
                    e.Cancel = true;
                    HideToTray();
                    return;
                }
                _pollTimer.Stop();
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            };
        }

        private void HideToTray()
        {
            Hide();
            _trayIcon.ShowBalloonTip(1500, "시스템 사운드 음소거", "트레이에서 실행 중입니다. 더블클릭하면 다시 열립니다.", ToolTipIcon.Info);
        }

        public void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void ToggleMute()
        {
            var st = AudioCore.GetSystemSoundsStatus();
            bool nextMute = !st.IsMuted;
            _targetMuted = nextMute;
            AudioCore.SetSystemSoundsMute(nextMute);
            RefreshState();
        }

        private void OnPollTick()
        {
            var st = AudioCore.GetSystemSoundsStatus();
            if (_keepLockedCheck.Checked && _targetMuted && st.Found && !st.IsMuted)
            {
                AudioCore.SetSystemSoundsMute(true);
                st = AudioCore.GetSystemSoundsStatus();
            }
            UpdateUI(st);
        }

        private void RefreshState()
        {
            var st = AudioCore.GetSystemSoundsStatus();
            _targetMuted = st.IsMuted;
            UpdateUI(st);
        }

        private void UpdateUI(SystemSoundsStatus st)
        {
            if (!st.Found)
            {
                _statusIcon.Text = "⚠️";
                _statusTitle.Text = "오디오 장치 없음";
                _statusSub.Text = "활성화된 재생 장치를 찾을 수 없습니다.";
                return;
            }

            if (st.IsMuted)
            {
                _statusIcon.Text = "🔇";
                _statusTitle.Text = "시스템 사운드: 음소거됨";
                _statusTitle.ForeColor = Color.FromArgb(255, 118, 118);
                _statusSub.Text = "Windows 알림음이 꺼져 있습니다.";
                _toggleBtn.Text = "시스템 사운드 음소거 해제";
                _toggleBtn.BackColor = Color.FromArgb(46, 160, 108);
                _toggleBtn.ForeColor = Color.White;
                _trayIcon.Text = "시스템 사운드: 음소거됨";
            }
            else
            {
                _statusIcon.Text = "🔊";
                _statusTitle.Text = "시스템 사운드: 켜짐";
                _statusTitle.ForeColor = Color.FromArgb(98, 214, 158);
                _statusSub.Text = string.Format("현재 볼륨: {0}%", (int)Math.Round(st.Volume * 100));
                _toggleBtn.Text = "시스템 사운드 음소거";
                _toggleBtn.BackColor = Color.FromArgb(214, 79, 79);
                _toggleBtn.ForeColor = Color.White;
                _trayIcon.Text = "시스템 사운드: 켜짐";
            }
        }
    }
}
