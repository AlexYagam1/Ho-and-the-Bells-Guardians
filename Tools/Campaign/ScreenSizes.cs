using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class GameViewResolution
{
    public static object Set(int width,int height)
    {
        var assembly=typeof(Editor).Assembly;
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        var sizes=sizesType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
        var groupType=assembly.GetType("UnityEditor.GameViewSizeGroupType");
        var group=sizesType.GetMethod("GetGroup",flags).Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
        var groupClass=group.GetType();
        int index=(int)groupClass.GetMethod("GetBuiltinCount",flags).Invoke(group,null)+(int)groupClass.GetMethod("GetCustomCount",flags).Invoke(group,null);
        var kind=assembly.GetType("UnityEditor.GameViewSizeType");
        var size=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),flags,null,
            new object[]{Enum.Parse(kind,"FixedResolution"),width,height,"Presentation QA "+width+"x"+height},null);
        groupClass.GetMethod("AddCustomSize",flags).Invoke(group,new[]{size});
        var viewType=assembly.GetType("UnityEditor.GameView");
        var view=Resources.FindObjectsOfTypeAll(viewType).FirstOrDefault() as EditorWindow;
        if(!view)view=EditorWindow.GetWindow(viewType,false,"Game",false);
        var selected=viewType.GetProperty("selectedSizeIndex",flags);
        if(SessionState.GetInt("Presentation.PreviousGameSize",-1)<0)SessionState.SetInt("Presentation.PreviousGameSize",(int)selected.GetValue(view));
        selected.SetValue(view,index);view.Repaint();return new{width,height,index};
    }
    public static void Restore()
    {
        var type=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var view=Resources.FindObjectsOfTypeAll(type).FirstOrDefault() as EditorWindow;
        int previous=SessionState.GetInt("Presentation.PreviousGameSize",-1);
        if(view && previous>=0)type.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(view,previous);
        SessionState.EraseInt("Presentation.PreviousGameSize");
    }
}

public static class CampaignScreenSizes
{
 public static object FourThree()=>GameViewResolution.Set(1280,960);
 public static void Restore()=>GameViewResolution.Restore();
}