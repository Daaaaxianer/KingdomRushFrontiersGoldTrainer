using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

internal static class PortableAssets
{
    internal static string Hash(string path) {
        using(var f=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();
    }
    internal static bool Compatible(string exe) {
        return Hash(exe)==BuildInfo.GameHash && Hash(Path.Combine(Path.GetDirectoryName(exe),"lua51.dll"))==BuildInfo.LuaHash;
    }
    internal static Process FindGame() {
        Process found=null;int incompatible=0, inaccessible=0;
        foreach(var process in Process.GetProcessesByName("Kingdom Rush Frontiers")) {
            bool match=false;
            try {
                var main=process.MainModule;
                if(main!=null && !(match=Compatible(main.FileName))) incompatible++;
            }
            catch(System.ComponentModel.Win32Exception ex) {
                // The process may be visible before its modules can be enumerated.
                if(ex.NativeErrorCode!=299 && ex.NativeErrorCode!=6 && !process.HasExited) inaccessible++;
            }
            catch(InvalidOperationException) {}
            catch(IOException) {incompatible++;}
            catch(UnauthorizedAccessException) {inaccessible++;}
            if(!match){process.Dispose();continue;}
            if(found!=null){found.Dispose();process.Dispose();throw new IOException("发现多个兼容的游戏进程，请只保留一个再连接。");}
            found=process;
        }
        if(found!=null)return found;
        if(inaccessible>0)throw new IOException("无法读取游戏进程。请让游戏与修改器以相同的普通用户权限运行。");
        if(incompatible>0)throw new IOException("找到了游戏，但版本或运行库不匹配。此工具适配 Frontiers 本机版本，请重新适配。");
        return null;
    }
    internal static string EnsureBridge() {
        string directory=Path.Combine(Path.GetTempPath(),"KRFLocalGoldTrainer",BuildInfo.BridgeHash);
        Directory.CreateDirectory(directory);
        string target=Path.Combine(directory,"KRFLocalGoldBridge.dll");
        if(File.Exists(target)) {
            if(Hash(target)!=BuildInfo.BridgeHash)throw new IOException("临时连接模块校验失败，请退出游戏后清理该工具的临时缓存再试。");
            return target;
        }
        string pending=Path.Combine(directory,Guid.NewGuid().ToString("N")+".tmp");
        try {
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("KRFLocalGoldBridge")) {
                if(input==null)throw new IOException("应用内缺少连接模块。");
                using(var output=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None))input.CopyTo(output);
            }
            if(Hash(pending)!=BuildInfo.BridgeHash)throw new IOException("应用内连接模块校验失败。");
            File.Move(pending,target);
            return target;
        }finally{if(File.Exists(pending))File.Delete(pending);}
    }
    internal static string BackupRoot {
        get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KRFLocalGoldTrainer","存档备份");}
    }
}
