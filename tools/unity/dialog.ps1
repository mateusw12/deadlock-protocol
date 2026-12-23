# Lista os diálogos modais do Editor deste projeto (título e botões). O CLI do Unity não os enxerga durante a recarga de scripts.
Add-Type @"
using System;using System.Text;using System.Collections.Generic;using System.Runtime.InteropServices;
public class Dlg{ delegate bool E(IntPtr h,IntPtr l);[DllImport("user32.dll")]static extern bool EnumWindows(E e,IntPtr l);[DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr p,E e,IntPtr l);[DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int n);
static string T(IntPtr h){var a=new StringBuilder(2000);GetWindowText(h,a,2000);return a.ToString();}static string C(IntPtr h){var a=new StringBuilder(300);GetClassName(h,a,300);return a.ToString();}
public static List<string> L(uint id){var r=new List<string>();EnumWindows((h,l)=>{uint p;GetWindowThreadProcessId(h,out p);if(p==id&&C(h)=="#32770"){var s=T(h)+" :";EnumChildWindows(h,(c,m)=>{if(C(c)=="Button")s+=" ["+T(c)+"]";return true;},IntPtr.Zero);r.Add(s);}return true;},IntPtr.Zero);return r;}}
"@
Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -match 'deadlock-protocol' -and $_.CommandLine -notmatch 'AssetImportWorker' } | ForEach-Object { [Dlg]::L($_.ProcessId) }
