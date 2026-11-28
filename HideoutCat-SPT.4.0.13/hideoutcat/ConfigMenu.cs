namespace HideoutCat;

using System;
using UnityEngine;
using HideoutCat.CatData;

public class ConfigMenu : MonoBehaviour
{
    private bool _showMenu;
    private Rect _windowRect = new(20, 20, 420, 520);
    private Vector2 _scrollPos;
    
    private bool _catTab = true;
    private bool _audioTab;
    private bool _behaviorTab;
    private bool _movementTab;
    private bool _spawnTab;
    
    private float _meowVolume;
    private float _stepVolume;
    private bool _stepsEnabled;
    private float _meowFrequency;
    private float _proximityMeowDistance;
    private float _walkSpeed;
    private float _wanderFrequency;
    private bool _catEnabled;
    private ECatCoat _coat;
    private Color _eyeColor;
    
    private bool _loaded;
    
    private void Start()
    {
        LoadValues();
    }
    
    private void LoadValues()
    {
        _meowVolume = Plugin.MeowVolume.Value;
        _stepVolume = Plugin.StepVolume.Value;
        _stepsEnabled = Plugin.StepsEnabled.Value;
        _meowFrequency = Plugin.MeowFrequency.Value;
        _proximityMeowDistance = Plugin.ProximityMeowDistance.Value;
        _walkSpeed = Plugin.WalkSpeed.Value;
        _wanderFrequency = Plugin.IdleWanderChance.Value;
        _catEnabled = Plugin.CatEnabled.Value;
        _coat = Plugin.Coat.Value;
        _eyeColor = Plugin.EyeColor.Value;
        _loaded = true;
    }
    
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F12))
        {
            _showMenu = !_showMenu;
            if (_showMenu) LoadValues();
        }
    }
    
    private void OnGUI()
    {
        if (!_showMenu || !_loaded) return;
        
        _windowRect = GUI.Window(0x1337, _windowRect, DrawWindow, 
            $"<color=#58a6ff><b>HideoutCat</b></color>  <color=#888>1.1.2-SPT.4.0.13</color>");
        
        if (_windowRect.x < 0) _windowRect.x = 0;
        if (_windowRect.y < 0) _windowRect.y = 0;
        if (_windowRect.x + _windowRect.width > Screen.width) 
            _windowRect.x = Screen.width - _windowRect.width;
        if (_windowRect.y + _windowRect.height > Screen.height) 
            _windowRect.y = Screen.height - _windowRect.height;
    }
    
    private void DrawWindow(int id)
    {
        _scrollPos = GUILayout.BeginScrollView(_scrollPos);
        GUILayout.Space(10);
        
        // Cat tab
        _catTab = GUILayout.Toggle(_catTab, "🐱 Cat", GUI.skin.button);
        if (_catTab) DrawCatTab();
        
        GUILayout.Space(5);
        
        // Audio tab
        _audioTab = GUILayout.Toggle(_audioTab, "🔊 Audio", GUI.skin.button);
        if (_audioTab) DrawAudioTab();
        
        GUILayout.Space(5);
        
        // Behavior tab
        _behaviorTab = GUILayout.Toggle(_behaviorTab, "🧠 Behavior", GUI.skin.button);
        if (_behaviorTab) DrawBehaviorTab();
        
        GUILayout.Space(5);
        
        // Movement tab
        _movementTab = GUILayout.Toggle(_movementTab, "🏃 Movement", GUI.skin.button);
        if (_movementTab) DrawMovementTab();
        
        GUILayout.Space(5);
        
        // Spawning tab
        _spawnTab = GUILayout.Toggle(_spawnTab, "✨ Spawning", GUI.skin.button);
        if (_spawnTab) DrawSpawningTab();
        
        GUILayout.Space(10);
        GUILayout.EndScrollView();
        
        if (GUI.Button(new Rect(_windowRect.width - 28, 2, 26, 20), "X"))
        {
            _showMenu = false;
        }
        
        GUI.DragWindow();
    }
    
    private void DrawCatTab()
    {
        GUILayout.Label("<b>Coat</b>");
        var coatNames = Enum.GetNames(typeof(ECatCoat));
        for (int i = 0; i < coatNames.Length; i++)
        {
            if (GUILayout.Toggle(_coat.ToString() == coatNames[i], coatNames[i]))
            {
                _coat = (ECatCoat)i;
                Plugin.Coat.Value = _coat;
            }
        }
        
        GUILayout.Space(10);
        GUILayout.Label("<b>Eye Colour</b>");
        _eyeColor.r = GUILayout.HorizontalSlider(_eyeColor.r, 0f, 1f);
        _eyeColor.g = GUILayout.HorizontalSlider(_eyeColor.g, 0f, 1f);
        _eyeColor.b = GUILayout.HorizontalSlider(_eyeColor.b, 0f, 1f);
        Plugin.EyeColor.Value = _eyeColor;
    }
    
    private void DrawAudioTab()
    {
        GUILayout.Label($"<b>Meow Volume</b>: {_meowVolume:F2}");
        _meowVolume = GUILayout.HorizontalSlider(_meowVolume, 0f, 1f);
        Plugin.MeowVolume.Value = _meowVolume;
        
        GUILayout.Space(10);
        GUILayout.Label($"<b>Step Volume</b>: {_stepVolume:F2}");
        _stepVolume = GUILayout.HorizontalSlider(_stepVolume, 0f, 1f);
        Plugin.StepVolume.Value = _stepVolume;
        
        GUILayout.Space(10);
        GUILayout.Label("<b>Footsteps Enabled</b>");
        _stepsEnabled = GUILayout.Toggle(_stepsEnabled, _stepsEnabled ? "Yes" : "No");
        Plugin.StepsEnabled.Value = _stepsEnabled;
    }
    
    private void DrawBehaviorTab()
    {
        GUILayout.Label($"<b>Meow Frequency</b>: {_meowFrequency:F0}s");
        _meowFrequency = GUILayout.HorizontalSlider(_meowFrequency, 10f, 300f);
        Plugin.MeowFrequency.Value = _meowFrequency;
        
        GUILayout.Space(10);
        GUILayout.Label($"<b>Proximity Meow Distance</b>: {_proximityMeowDistance:F1}m");
        _proximityMeowDistance = GUILayout.HorizontalSlider(_proximityMeowDistance, 1f, 20f);
        Plugin.ProximityMeowDistance.Value = _proximityMeowDistance;
    }
    
    private void DrawMovementTab()
    {
        GUILayout.Label($"<b>Walk Speed</b>: {_walkSpeed:F2}x");
        _walkSpeed = GUILayout.HorizontalSlider(_walkSpeed, 0.5f, 3f);
        Plugin.WalkSpeed.Value = _walkSpeed;
        
        GUILayout.Space(10);
        GUILayout.Label($"<b>Wander Frequency</b>: {_wanderFrequency:F0}s");
        _wanderFrequency = GUILayout.HorizontalSlider(_wanderFrequency, 5f, 120f);
        Plugin.IdleWanderChance.Value = _wanderFrequency;
    }
    
    private void DrawSpawningTab()
    {
        GUILayout.Label("<b>Enable Cat</b>");
        _catEnabled = GUILayout.Toggle(_catEnabled, _catEnabled ? "Yes" : "No");
        Plugin.CatEnabled.Value = _catEnabled;
    }
}
