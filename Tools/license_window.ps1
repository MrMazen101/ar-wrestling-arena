# Small window: YOU paste the Vuforia license key and press Save. The key is never printed.
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$config = 'D:\JohnCenaAR_Final\AR_JohnCena\Assets\Resources\VuforiaConfiguration.asset'
$form = New-Object Windows.Forms.Form -Property @{ Text='Vuforia License Key'; Width=640; Height=330; StartPosition='CenterScreen'; TopMost=$true; FormBorderStyle='FixedDialog'; MaximizeBox=$false; RightToLeft='Yes'; RightToLeftLayout=$true }
$label = New-Object Windows.Forms.Label -Property @{ Text='الصق الـ License Key هنا (Ctrl+V) وبعدين دوس حفظ'; Left=16; Top=14; Width=590; Height=30; Font=(New-Object Drawing.Font('Segoe UI',12)) }
$box = New-Object Windows.Forms.TextBox -Property @{ Left=16; Top=50; Width=590; Height=140; Multiline=$true; RightToLeft='No'; ScrollBars='Vertical' }
$note = New-Object Windows.Forms.Label -Property @{ Left=16; Top=198; Width=590; Height=26; ForeColor='Firebrick'; Font=(New-Object Drawing.Font('Segoe UI',10)) }
$save = New-Object Windows.Forms.Button -Property @{ Text='حفظ'; Left=16; Top=230; Width=150; Height=42; Font=(New-Object Drawing.Font('Segoe UI',12)) }
$script:saved = 0
$save.Add_Click({
  $key = $box.Text -replace '\s',''
  if ($key.Length -lt 300 -or $key -notmatch '^[A-Za-z0-9+/=]+$') { $note.Text = "ده مش الـ key كامل ($($key.Length) حرف). انسخه كله والصقه تاني."; return }
  $text = [IO.File]::ReadAllText($config)
  $text = [regex]::Replace($text, '(?m)^(\s*vuforiaLicenseKey:)[^\r\n]*', { param($m) $m.Groups[1].Value + ' ' + $key })
  [IO.File]::WriteAllText($config, $text, (New-Object Text.UTF8Encoding($false)))
  $check = [regex]::Match([IO.File]::ReadAllText($config), '(?m)^\s*vuforiaLicenseKey: (\S+)').Groups[1].Value
  if ($check -eq $key) { $script:saved = $key.Length; $form.Close() } else { $note.Text = 'الحفظ فشل. جرّب تاني.' }
})
$form.Controls.AddRange(@($label,$box,$note,$save)); $form.Add_Shown({ $form.Activate(); $box.Focus() })
[void]$form.ShowDialog()
if ($script:saved) { "SAVED length=$($script:saved)" } else { 'CLOSED without saving' }
