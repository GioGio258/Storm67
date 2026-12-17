using System.Collections.Generic;
using UnityEngine.Scripting;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

// SteamVR may expose Touch or Index. Only suggest BD input paths to a
// native PC runtime if it actually advertises the PICO controller extension.
#if UNITY_EDITOR
[UnityEditor.XR.OpenXR.Features.OpenXRFeature(
    UiName="67  /  PICO PC controllers",Company="Block World",
    BuildTargetGroups=new[]{UnityEditor.BuildTargetGroup.Standalone},
    Version="1.0.0",FeatureId="com.blockworld.storm67.bd",
    Category=UnityEditor.XR.OpenXR.Features.FeatureCategory.Interaction,
    OpenxrExtensionStrings="XR_BD_controller_interaction")]
#endif
public class PicoDesktopProfile : OpenXRInteractionFeature {
    const string Ext="XR_BD_controller_interaction";
    [Preserve,InputControlLayout(displayName="PICO PC",commonUsages=new[]{"LeftHand","RightHand"})]
    public class DesktopPicoPad : OculusTouchControllerProfile.OculusTouchController {}

    protected override void RegisterDeviceLayout(){
        UnityEngine.InputSystem.InputSystem.RegisterLayout<DesktopPicoPad>(matches:
            new InputDeviceMatcher().WithInterface(XRUtilities.InterfaceMatchAnyVersion).WithProduct("^Storm Pico (4|Ultra)$"));
    }
    protected override void UnregisterDeviceLayout(){
        UnityEngine.InputSystem.InputSystem.RemoveLayout(nameof(DesktopPicoPad));
    }
    protected override string GetDeviceLayoutName()=>nameof(DesktopPicoPad);
    protected override void RegisterActionMapsWithRuntime(){
        if(!OpenXRRuntime.IsExtensionEnabled(Ext))return;
        AddPair("pico4_controller","4");
        AddPair("pico4s_controller","Ultra");
    }
    void AddPair(string model,string name){
        string profile="/interaction_profiles/bytedance/"+model;
        var hands=InputDeviceCharacteristics.HeldInHand|InputDeviceCharacteristics.TrackedDevice|InputDeviceCharacteristics.Controller;
        var entries=new List<ActionConfig>();
        void Add(string control,string usage,ActionType kind,string path,string other=null,bool leftOnly=false){
            var binds=new List<ActionBinding>();
            var a=new ActionBinding{interactionProfileName=profile,interactionPath=path};
            if(other!=null||leftOnly)a.userPaths=new List<string>{UserPaths.leftHand};
            binds.Add(a);
            if(other!=null)binds.Add(new ActionBinding{interactionProfileName=profile,
                interactionPath=other,userPaths=new List<string>{UserPaths.rightHand}});
            entries.Add(new ActionConfig{name=control,localizedName=usage,type=kind,
                usages=new List<string>{usage},bindings=binds});
        }
        const ActionType button=ActionType.Binary,axis=ActionType.Axis1D;
        Add("thumbstick","Primary2DAxis",ActionType.Axis2D,"/input/thumbstick");
        Add("grip","Grip",axis,"/input/squeeze/value");
        Add("gripPressed","GripButton",button,"/input/squeeze/click");
        Add("menu","MenuButton",button,"/input/menu/click",null,true);
        Add("primaryButton","PrimaryButton",button,"/input/x/click","/input/a/click");
        Add("primaryTouched","PrimaryTouch",button,"/input/x/touch","/input/a/touch");
        Add("secondaryButton","SecondaryButton",button,"/input/y/click","/input/b/click");
        Add("secondaryTouched","SecondaryTouch",button,"/input/y/touch","/input/b/touch");
        Add("trigger","Trigger",axis,"/input/trigger/value");
        Add("triggerPressed","TriggerButton",button,"/input/trigger/click");
        Add("triggerTouched","TriggerTouch",button,"/input/trigger/touch");
        Add("thumbstickClicked","Primary2DAxisClick",button,"/input/thumbstick/click");
        Add("thumbstickTouched","Primary2DAxisTouch",button,"/input/thumbstick/touch");
        Add("devicePose","Device",ActionType.Pose,"/input/grip/pose");
        Add("pointer","Pointer",ActionType.Pose,"/input/aim/pose");
        Add("haptic","Haptic",ActionType.Vibrate,"/output/haptic");
        AddActionMap(new ActionMapConfig{
            name="storm"+model,localizedName="Storm Pico "+name,manufacturer="PICO",
            desiredInteractionProfile=profile,serialNumber="",actions=entries,
            deviceInfos=new List<DeviceConfig>{
                new DeviceConfig{userPath=UserPaths.leftHand,characteristics=hands|InputDeviceCharacteristics.Left},
                new DeviceConfig{userPath=UserPaths.rightHand,characteristics=hands|InputDeviceCharacteristics.Right}
            }
        });
    }
}
