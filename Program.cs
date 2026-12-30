using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NovaInstaller
{
    static class Program
    {
        [STAThread] static void Main() { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new MainForm()); }
    }
    sealed class MainForm : Form
    {
        readonly ListView apps = new ListView();
        readonly ListBox queue = new ListBox();
        readonly Label status = new Label();
        readonly string[] uninstallRoots = { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
        public MainForm()
        {
            Text = "NOVA INSTALLER"; Width = 1040; Height = 680; MinimumSize = new Size(850, 540);
            BackColor = Color.FromArgb(19, 21, 25); ForeColor = Color.Gainsboro; Font = new Font("Segoe UI", 9);
            var header = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Color.FromArgb(25, 28, 33) };
            var logo = new Label { Text = "NOVA  /  INSTALLER", ForeColor = Color.White, Font = new Font("Segoe UI", 19, FontStyle.Bold), AutoSize = true, Location = new Point(22, 18) }; header.Controls.Add(logo);
            var sub = new Label { Text = "Установка • программы • проверка подписи", ForeColor = Color.Silver, AutoSize = true, Location = new Point(300, 31) }; header.Controls.Add(sub); Controls.Add(header);
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(12, 9, 0, 0), BackColor = Color.FromArgb(30, 33, 39) };
            AddButton(bar, "Обновить список", (s,e)=>LoadApps()); AddButton(bar, "Добавить установщик", (s,e)=>PickInstaller()); AddButton(bar, "Установить очередь", (s,e)=>RunQueue()); AddButton(bar, "Удалить выбранное", (s,e)=>UninstallSelected()); AddButton(bar, "Проверить подпись", (s,e)=>VerifySelectedFile()); Controls.Add(bar);
            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 700, BackColor = BackColor }; Controls.Add(split); split.BringToFront();
            apps.Dock = DockStyle.Fill; apps.View = View.Details; apps.FullRowSelect = true; apps.GridLines = false; apps.BackColor = Color.FromArgb(24,27,32); apps.ForeColor = Color.Gainsboro;
            apps.Columns.Add("Установленная программа", 310); apps.Columns.Add("Версия", 110); apps.Columns.Add("Издатель", 180); apps.Columns.Add("Источник", 90); split.Panel1.Controls.Add(apps);
            var qtitle = new Label { Text = "ОЧЕРЕДЬ УСТАНОВКИ", Dock = DockStyle.Top, Height = 34, Padding = new Padding(10), ForeColor = Color.White, BackColor = Color.FromArgb(30,33,39) };
            queue.Dock = DockStyle.Fill; queue.BackColor = Color.FromArgb(24,27,32); queue.ForeColor = Color.Gainsboro;
            split.Panel2.Controls.Add(queue); split.Panel2.Controls.Add(qtitle);
            status.Dock = DockStyle.Bottom; status.Height = 28; status.Padding = new Padding(10,6,0,0); status.Text = "Готово. Для установки выберите EXE, MSI или пакет .nova."; status.BackColor = Color.FromArgb(30,33,39); Controls.Add(status);
            LoadApps();
        }
        void AddButton(Control parent, string text, EventHandler click) { var b = new Button { Text=text, Width=150, Height=32, FlatStyle=FlatStyle.Flat, BackColor=Color.FromArgb(48,53,62), ForeColor=Color.White, Margin=new Padding(4,0,4,0) }; b.FlatAppearance.BorderColor=Color.FromArgb(65,72,82); b.Click += click; parent.Controls.Add(b); }
        void LoadApps()
        {
            apps.Items.Clear(); int count=0;
            foreach (var root in uninstallRoots) using (var key=Registry.LocalMachine.OpenSubKey(root)) if(key!=null) foreach(var n in key.GetSubKeyNames()) using(var k=key.OpenSubKey(n))
            { var name=Convert.ToString(k.GetValue("DisplayName")); if(String.IsNullOrWhiteSpace(name)) continue; var item=new ListViewItem(name); item.SubItems.Add(Convert.ToString(k.GetValue("DisplayVersion"))); item.SubItems.Add(Convert.ToString(k.GetValue("Publisher"))); item.SubItems.Add(root.Contains("WOW6432")?"32-bit":"64-bit"); item.Tag=k.GetValue("UninstallString"); apps.Items.Add(item); count++; }
            status.Text="Найдено программ: "+count+". Данные получены из реестра Windows.";
        }
        void PickInstaller()
        {
            using(var d=new OpenFileDialog { Filter="Установщики и пакеты|*.exe;*.msi;*.nova|Все файлы|*.*", Multiselect=true, Title="Добавить в очередь Nova" })
            if(d.ShowDialog()==DialogResult.OK) foreach(var f in d.FileNames) { queue.Items.Add(f); status.Text="Добавлено в очередь: "+Path.GetFileName(f); }
        }
        void RunQueue()
        {
            if(queue.Items.Count==0) { MessageBox.Show("Очередь пуста."); return; }
            for(int i=0;i<queue.Items.Count;i++)
            {
                string f=Convert.ToString(queue.Items[i]); if(!File.Exists(f)) { status.Text="Файл не найден: "+f; continue; }
                try { var psi=new ProcessStartInfo(); if(Path.GetExtension(f).Equals(".msi",StringComparison.OrdinalIgnoreCase)) { psi.FileName="msiexec.exe"; psi.Arguments="/i \""+f+"\""; } else if(Path.GetExtension(f).Equals(".nova",StringComparison.OrdinalIgnoreCase)) { MessageBox.Show("Формат .nova зарезервирован. Для этого файла пока нет установленного обработчика."); continue; } else psi.FileName=f; psi.UseShellExecute=true; psi.Verb="runas"; Process.Start(psi); status.Text="Запущен установщик: "+Path.GetFileName(f); }
                catch(Exception ex) { status.Text="Ошибка запуска: "+ex.Message; }
            }
            queue.Items.Clear();
        }
        void UninstallSelected()
        {
            if(apps.SelectedItems.Count==0) return; var item=apps.SelectedItems[0]; string cmd=Convert.ToString(item.Tag);
            if(String.IsNullOrWhiteSpace(cmd)) { MessageBox.Show("Для этой программы Windows не предоставила команду удаления."); return; }
            if(MessageBox.Show("Запустить удаление программы «"+item.Text+"»?","Nova Installer",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
            try { Process.Start(new ProcessStartInfo("cmd.exe","/c "+cmd) { UseShellExecute=true, Verb="runas" }); } catch(Exception ex) { MessageBox.Show(ex.Message); }
        }
        void VerifySelectedFile()
        {
            using(var d=new OpenFileDialog { Filter="Файлы программ|*.exe;*.dll;*.msi|Все файлы|*.*" }) if(d.ShowDialog()==DialogResult.OK)
            try { var cert=X509Certificate.CreateFromSignedFile(d.FileName); var c=new X509Certificate2(cert); MessageBox.Show("Цифровая подпись обнаружена.\nИздатель: "+c.GetNameInfo(X509NameType.SimpleName,false)+"\nСрок действия: "+c.NotBefore.ToShortDateString()+" — "+c.NotAfter.ToShortDateString()+"\n\nЭто не заменяет полную проверку цепочки доверия Windows.","Проверка подписи"); }
            catch { MessageBox.Show("Подпись не найдена или сертификат не удалось прочитать. Не запускайте файл, если источник неизвестен.","Проверка подписи",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        }
    }
}