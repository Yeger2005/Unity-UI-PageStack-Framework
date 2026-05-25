using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PopPanel : UIBase
{
    public PopPanel()
    {
        panelName = "PopPanel";
        panelType = UIPanelType.Pop;
    }
    private Transform panel;
    public override void OnLoad()
    {
        panel = this.m_gameObject.transform;       
        RegisterButtonEvent("Button_cancel", (string btnName) =>
        {
           // Close(this);
        }, panel);
    }

    public override void OnShow()
    {

    }
    public override void OnHide()
    {
        
    }

   
}
