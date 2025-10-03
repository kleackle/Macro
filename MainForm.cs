using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KnightOnlineMacro
{
    public partial class MainForm : Form
    {
        // Windows API fonksiyonları
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern short VkKeyScan(char ch);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        // Hotkey sabitleri
        private const int HOTKEY_ID = 9000;
        private const int VK_PAGEUP = 0x21; // Page Up tuşu
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;

        // Hook delegate
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private LowLevelKeyboardProc _proc = HookCallback;
        private static IntPtr _hookID = IntPtr.Zero;

        // Tuş basma sabitleri
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

        // Skill sayfaları (F1-F12)
        private readonly Dictionary<int, SkillPage> skillPages = new Dictionary<int, SkillPage>();
        
        // Z tuşu macro ayarları
        private int zKeyInterval = 1000; // 1 saniye
        private bool zKeyEnabled = false;
        
        // R tuşu macro ayarları
        private int rKeyInterval = 500; // 0.5 saniye
        private bool rKeyEnabled = false;

        // Macro durumu
        private bool isMacroRunning = false;
        private CancellationTokenSource cancellationTokenSource;

        // UI Kontrolleri
        private TabControl tabControl;
        private Button startStopButton;
        private Label statusLabel;
        private GroupBox zKeyGroup;
        private GroupBox rKeyGroup;
        private Label hotkeyLabel;

        public MainForm()
        {
            InitializeComponent();
            InitializeSkillPages();
            SetupHotkey();
        }

        private void InitializeComponent()
        {
            this.Text = "XyK7mN2pQ9wR";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // Ana tab control
            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Location = new Point(0, 0)
            };

            // Skill sayfaları tab'ı
            var skillTab = new TabPage("Skill Sayfaları");
            tabControl.TabPages.Add(skillTab);

            // Z tuşu tab'ı
            var zKeyTab = new TabPage("Z Tuşu (Mob Tutma)");
            tabControl.TabPages.Add(zKeyTab);

            // R tuşu tab'ı
            var rKeyTab = new TabPage("R Tuşu (Otomatik Saldırı)");
            tabControl.TabPages.Add(rKeyTab);

            // Skill sayfaları içeriği
            InitializeSkillPagesTab(skillTab);

            // Z tuşu içeriği
            InitializeZKeyTab(zKeyTab);

            // R tuşu içeriği
            InitializeRKeyTab(rKeyTab);

            // Ana kontroller
            var mainPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 80
            };

            startStopButton = new Button
            {
                Text = "Macro Başlat",
                Size = new Size(120, 40),
                Location = new Point(20, 20),
                BackColor = Color.LightGreen
            };
            startStopButton.Click += StartStopButton_Click;

            statusLabel = new Label
            {
                Text = "Durum: Durduruldu",
                Size = new Size(200, 20),
                Location = new Point(160, 30),
                Font = new Font("Arial", 10, FontStyle.Bold)
            };

            hotkeyLabel = new Label
            {
                Text = "Page Up: Macro Başlat/Durdur",
                Size = new Size(250, 20),
                Location = new Point(380, 30),
                Font = new Font("Arial", 9, FontStyle.Italic),
                ForeColor = Color.Blue
            };

            mainPanel.Controls.Add(startStopButton);
            mainPanel.Controls.Add(statusLabel);
            mainPanel.Controls.Add(hotkeyLabel);

            this.Controls.Add(tabControl);
            this.Controls.Add(mainPanel);
        }

        private void InitializeSkillPagesTab(TabPage tab)
        {
            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };

            var yPosition = 10;
            for (int page = 1; page <= 12; page++)
            {
                var pageGroup = new GroupBox
                {
                    Text = $"F{page} Sayfası",
                    Size = new Size(750, 80),
                    Location = new Point(10, yPosition)
                };

                var skillPage = new SkillPage(page);
                skillPages[page] = skillPage;

                for (int skill = 1; skill <= 10; skill++)
                {
                    var skillIndex = skill == 10 ? 0 : skill; // 10. skill = 0 tuşu
                    var skillLabel = new Label
                    {
                        Text = skillIndex.ToString(),
                        Size = new Size(20, 20),
                        Location = new Point(10 + (skill - 1) * 70, 25),
                        TextAlign = ContentAlignment.MiddleCenter
                    };

                    var skillCheckBox = new CheckBox
                    {
                        Size = new Size(15, 15),
                        Location = new Point(10 + (skill - 1) * 70, 50)
                    };
                    skillCheckBox.CheckedChanged += (s, e) => 
                        skillPage.SetSkillEnabled(skillIndex, skillCheckBox.Checked);

                    var skillInterval = new NumericUpDown
                    {
                        Size = new Size(50, 20),
                        Location = new Point(30 + (skill - 1) * 70, 48),
                        Minimum = 100,
                        Maximum = 10000,
                        Value = 1000,
                        Increment = 100
                    };
                    skillInterval.ValueChanged += (s, e) => 
                        skillPage.SetSkillInterval(skillIndex, (int)skillInterval.Value);

                    pageGroup.Controls.Add(skillLabel);
                    pageGroup.Controls.Add(skillCheckBox);
                    pageGroup.Controls.Add(skillInterval);
                }

                scrollPanel.Controls.Add(pageGroup);
                yPosition += 90;
            }

            tab.Controls.Add(scrollPanel);
        }

        private void InitializeZKeyTab(TabPage tab)
        {
            zKeyGroup = new GroupBox
            {
                Text = "Z Tuşu Ayarları (Mob Tutma)",
                Size = new Size(400, 150),
                Location = new Point(20, 20)
            };

            var zKeyCheckBox = new CheckBox
            {
                Text = "Z Tuşu Macro Aktif",
                Size = new Size(150, 20),
                Location = new Point(20, 30)
            };
            zKeyCheckBox.CheckedChanged += (s, e) => zKeyEnabled = zKeyCheckBox.Checked;

            var zKeyIntervalLabel = new Label
            {
                Text = "Basma Aralığı (ms):",
                Size = new Size(120, 20),
                Location = new Point(20, 60)
            };

            var zKeyIntervalNumeric = new NumericUpDown
            {
                Size = new Size(80, 20),
                Location = new Point(150, 58),
                Minimum = 100,
                Maximum = 10000,
                Value = 1000,
                Increment = 100
            };
            zKeyIntervalNumeric.ValueChanged += (s, e) => zKeyInterval = (int)zKeyIntervalNumeric.Value;

            var zKeyInfoLabel = new Label
            {
                Text = "Z tuşu etraftaki en yakın mob'u tutar",
                Size = new Size(300, 40),
                Location = new Point(20, 90),
                ForeColor = Color.Blue
            };

            zKeyGroup.Controls.Add(zKeyCheckBox);
            zKeyGroup.Controls.Add(zKeyIntervalLabel);
            zKeyGroup.Controls.Add(zKeyIntervalNumeric);
            zKeyGroup.Controls.Add(zKeyInfoLabel);

            tab.Controls.Add(zKeyGroup);
        }

        private void InitializeRKeyTab(TabPage tab)
        {
            rKeyGroup = new GroupBox
            {
                Text = "R Tuşu Ayarları (Otomatik Saldırı)",
                Size = new Size(400, 150),
                Location = new Point(20, 20)
            };

            var rKeyCheckBox = new CheckBox
            {
                Text = "R Tuşu Macro Aktif",
                Size = new Size(150, 20),
                Location = new Point(20, 30)
            };
            rKeyCheckBox.CheckedChanged += (s, e) => rKeyEnabled = rKeyCheckBox.Checked;

            var rKeyIntervalLabel = new Label
            {
                Text = "Basma Aralığı (ms):",
                Size = new Size(120, 20),
                Location = new Point(20, 60)
            };

            var rKeyIntervalNumeric = new NumericUpDown
            {
                Size = new Size(80, 20),
                Location = new Point(150, 58),
                Minimum = 100,
                Maximum = 10000,
                Value = 500,
                Increment = 100
            };
            rKeyIntervalNumeric.ValueChanged += (s, e) => rKeyInterval = (int)rKeyIntervalNumeric.Value;

            var rKeyInfoLabel = new Label
            {
                Text = "R tuşu otomatik saldırı yapar",
                Size = new Size(300, 40),
                Location = new Point(20, 90),
                ForeColor = Color.Blue
            };

            rKeyGroup.Controls.Add(rKeyCheckBox);
            rKeyGroup.Controls.Add(rKeyIntervalLabel);
            rKeyGroup.Controls.Add(rKeyIntervalNumeric);
            rKeyGroup.Controls.Add(rKeyInfoLabel);

            tab.Controls.Add(rKeyGroup);
        }

        private void InitializeSkillPages()
        {
            for (int page = 1; page <= 12; page++)
            {
                skillPages[page] = new SkillPage(page);
            }
        }

        private async void StartStopButton_Click(object sender, EventArgs e)
        {
            if (!isMacroRunning)
            {
                await StartMacro();
            }
            else
            {
                StopMacro();
            }
        }

        private async Task StartMacro()
        {
            isMacroRunning = true;
            startStopButton.Text = "Macro Durdur";
            startStopButton.BackColor = Color.LightCoral;
            statusLabel.Text = "Durum: Çalışıyor";
            statusLabel.ForeColor = Color.Green;

            cancellationTokenSource = new CancellationTokenSource();

            try
            {
                await Task.Run(() => RunMacroLoop(cancellationTokenSource.Token));
            }
            catch (OperationCanceledException)
            {
                // Normal durdurma
            }
        }

        private void StopMacro()
        {
            isMacroRunning = false;
            cancellationTokenSource?.Cancel();
            startStopButton.Text = "Macro Başlat";
            startStopButton.BackColor = Color.LightGreen;
            statusLabel.Text = "Durum: Durduruldu";
            statusLabel.ForeColor = Color.Red;
        }

        private async Task RunMacroLoop(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                // Skill sayfalarını kontrol et
                foreach (var page in skillPages.Values)
                {
                    if (cancellationToken.IsCancellationRequested) break;
                    
                    await page.ExecuteSkills(cancellationToken);
                }

                // Z tuşu macro
                if (zKeyEnabled && !cancellationToken.IsCancellationRequested)
                {
                    PressKey('Z');
                    await Task.Delay(zKeyInterval, cancellationToken);
                }

                // R tuşu macro
                if (rKeyEnabled && !cancellationToken.IsCancellationRequested)
                {
                    PressKey('R');
                    await Task.Delay(rKeyInterval, cancellationToken);
                }

                // Kısa bekleme
                await Task.Delay(50, cancellationToken);
            }
        }

        private void PressKey(char key)
        {
            try
            {
                short vk = VkKeyScan(key);
                byte vkCode = (byte)(vk & 0xFF);
                
                // Tuşu bas
                keybd_event(vkCode, 0, 0, UIntPtr.Zero);
                Thread.Sleep(50); // Kısa basma süresi
                
                // Tuşu bırak
                keybd_event(vkCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch (Exception ex)
            {
                // Hata durumunda sessizce devam et
                System.Diagnostics.Debug.WriteLine($"Tuş basma hatası: {ex.Message}");
            }
        }

        private void SetupHotkey()
        {
            // Low-level keyboard hook kurulumu
            _hookID = SetHook(_proc);
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                if (vkCode == VK_PAGEUP)
                {
                    // Page Up tuşuna basıldı
                    if (Application.OpenForms.Count > 0)
                    {
                        var mainForm = Application.OpenForms[0] as MainForm;
                        mainForm?.ToggleMacro();
                    }
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private void ToggleMacro()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(ToggleMacro));
                return;
            }

            if (!isMacroRunning)
            {
                _ = StartMacro();
            }
            else
            {
                StopMacro();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (isMacroRunning)
            {
                StopMacro();
            }
            
            // Hook'u temizle
            if (_hookID != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookID);
            }
            
            base.OnFormClosing(e);
        }
    }

    public class SkillPage
    {
        private readonly int pageNumber;
        private readonly Dictionary<int, Skill> skills = new Dictionary<int, Skill>();

        public SkillPage(int pageNumber)
        {
            this.pageNumber = pageNumber;
            
            // 1-9 ve 0 tuşları için skill'leri başlat
            for (int i = 1; i <= 9; i++)
            {
                skills[i] = new Skill(i, 1000); // Varsayılan 1 saniye
            }
            skills[0] = new Skill(0, 1000); // 0 tuşu
        }

        public void SetSkillEnabled(int skillNumber, bool enabled)
        {
            if (skills.ContainsKey(skillNumber))
            {
                skills[skillNumber].Enabled = enabled;
            }
        }

        public void SetSkillInterval(int skillNumber, int interval)
        {
            if (skills.ContainsKey(skillNumber))
            {
                skills[skillNumber].Interval = interval;
            }
        }

        public async Task ExecuteSkills(CancellationToken cancellationToken)
        {
            foreach (var skill in skills.Values)
            {
                if (cancellationToken.IsCancellationRequested) break;
                
                if (skill.Enabled && skill.ShouldExecute())
                {
                    skill.Execute();
                }
            }
        }
    }

    public class Skill
    {
        public int KeyNumber { get; }
        public bool Enabled { get; set; }
        public int Interval { get; set; }
        
        private DateTime lastExecution = DateTime.MinValue;

        public Skill(int keyNumber, int interval)
        {
            KeyNumber = keyNumber;
            Interval = interval;
            Enabled = false;
        }

        public bool ShouldExecute()
        {
            return DateTime.Now - lastExecution >= TimeSpan.FromMilliseconds(Interval);
        }

        public void Execute()
        {
            lastExecution = DateTime.Now;
            
            // Tuş basma işlemi burada yapılacak
            // Ana form'daki PressKey metodunu kullanmak için
            // bu kısım MainForm'dan çağrılacak
        }
    }
}
