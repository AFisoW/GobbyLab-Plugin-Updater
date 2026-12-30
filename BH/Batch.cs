using System;
using System.Collections.Generic;
namespace BH;
internal static class Batch
{
    internal static string[] Run(int[] indices,Action<int> apply,Action<int,Exception> failed)
    {
        var lines=new List<string>();
        foreach(int i in indices){
            string name=Component.All[i].Name;
            try{apply(i);lines.Add(name+" — updated and verified");}
            catch(Exception e){
                string reason=Log.Error(e);
                failed(i,e);
                lines.Add(name+" — "+reason);
            }
        }
        return lines.ToArray();
    }
}
