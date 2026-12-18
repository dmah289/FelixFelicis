#if PRIME_TWEEN_PRO
// ReSharper disable CompareOfFloatsByEqualityOperator
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using JetBrains.Annotations;
using PrimeTween;
using UnityEditor;
using UnityEngine;
using Mathf = PrimeTween.Mathf;
using Data = PrimeTween.TweenAnimation.Data;
using TweenType = PrimeTween.TweenAnimation.TweenType;

[CustomEditor(typeof(TweenAnimationComponent)), CanEditMultipleObjects]
internal class TweenAnimationComponentEditor : Editor {
    TweenAnimationPropDrawer propDrawer;

    void OnEnable() => propDrawer = new TweenAnimationPropDrawer();

    public override void OnInspectorGUI() {
        /*{
            bool doPause() {
                return false;
            }
            using (new EditorGUILayout.HorizontalScope()) {
                var a = (target as TweenAnimationComponent).animation;
                if (GUILayout.Button("Start")) {
                    a.SetRemainingCycles(false);
                }
                if (GUILayout.Button("End")) {
                    a.SetRemainingCycles(true);
                }
                if (GUILayout.Button("state = true")) {
                    a.state = true;
                    if (doPause()) {
                        a.isPaused = true;
                    }
                }
                if (GUILayout.Button("state = false")) {
                    a.state = false;
                    if (doPause()) {
                        a.isPaused = true;
                    }
                }
                if (GUILayout.Button("Complete")) {
                    a.Complete();
                }
                if (GUILayout.Button("Reset")) {
                    a.Reset();
                }
                if (GUILayout.Button("Stop")) {
                    a.Stop();
                }
            }
        }*/

        float iniY = GUILayoutUtility.GetRect(0f, 0f).yMax;
        serializedObject.Update();
        var prop = serializedObject.GetIterator();
        using (new EditorGUI.DisabledScope(true)) {
            // draw script name
            prop.NextVisible(true);
            EditorGUILayout.PropertyField(prop);
        }

        prop = serializedObject.FindProperty(nameof(TweenAnimationComponent.animation));
        { // draw TweenAnimation without a foldout
            Rect pos = GUILayoutUtility.GetLastRect();
            float space = EditorGUIUtility.standardVerticalSpacing * 1f;
            pos.y +=  EditorGUIUtility.singleLineHeight + space;
            float contentHeight = propDrawer.DrawContents(pos, prop, true);
            GUILayoutUtility.GetRect(0f, contentHeight + space); // same as EditorGUILayout.Space but works in Unity 2018
        }

        using (new EditorGUI.DisabledScope(TweenAnimation.isPreviewing)) {
            GUILayoutUtility.GetRect(0f, EditorGUIUtility.standardVerticalSpacing * 4f);
            prop.NextVisible(nameof(TweenAnimationComponent.onEnable));
            EditorGUILayout.PropertyField(prop);
            prop.NextVisible(nameof(TweenAnimationComponent.onDisable));
            EditorGUILayout.PropertyField(prop);
            serializedObject.ApplyModifiedProperties();
        }

        Rect fullRect = GUILayoutUtility.GetLastRect();
        fullRect.height = fullRect.yMax - iniY;
        fullRect.y = iniY;
        var evt = Event.current;
        if (evt.type == EventType.MouseDown && fullRect.Contains(evt.mousePosition) && TweenAnimation.isPreviewing) {
            // Debug.Log("Reset from custom inspector");
            foreach (var t in targets) {
                var component = t as TweenAnimationComponent;
                if (component.animation != null && component.animation.CanManipulate()) {
                    component.animation.Reset();
                }
            }
            evt.Use();
        }
    }
}

[CustomPropertyDrawer(typeof(TweenAnimation))]
internal class TweenAnimationPropDrawer : PropertyDrawer {
    readonly Dictionary<string, TweenAnimation[]> _targetsCache = new Dictionary<string, TweenAnimation[]>(1);
    TweenAnimation[] _targets;
    bool _isMouseDown;
    bool _wasPausedOnMouseDown;
    GUIContent _propNameGuiContent;
    GUIContent _triggerButtonGuiContent;
    GUIContent _stateButtonGuiContent;
    GUIContent _pauseButtonGuiContent;
    GUIContent _cycleModeGuiContent;
    GUIContent _interruptionModeGuiContent;
    GUIContent _resetOnCompletionGuiContent;
    readonly Dictionary<(TweenType, UnityEngine.Object), TweenAnimation.ValueWrapper> endValues = new Dictionary<(TweenType, UnityEngine.Object), TweenAnimation.ValueWrapper>();
    GUIStyle _totalDurationStyle;
    float _cachedListHeight;
    float _prevListHeight;
    [CanBeNull] internal static TweenAnimation _currentAnimation;

    public override float GetPropertyHeight(SerializedProperty prop, GUIContent label) {
        if (prop.isExpanded) {
            return DrawProperty(default, prop, false);
        }
        return EditorGUIUtility.singleLineHeight;
    }

    public override void OnGUI(Rect pos, SerializedProperty prop, GUIContent label) {
        DrawProperty(pos, prop, true);

        Event evt = Event.current;
        if (evt.type == EventType.MouseDown && pos.Contains(evt.mousePosition)) {
            foreach (TweenAnimation x in _targets) {
                if (TweenAnimation.isPreviewing && x.CanManipulate()) {
                    // Debug.Log("Reset from property drawer");
                    x.Reset();
                    evt.Use();
                }
            }
        }
    }

    float DrawControls(Rect pos, bool draw) {
        const float controlsHeight = 20;
        float result = controlsHeight + EditorGUIUtility.standardVerticalSpacing;
        if (!draw) {
            return result;
        }
        if (_targets.Length == 0) {
            EditorGUI.LabelField(pos, $"Target {nameof(TweenAnimation)} property not found.");
            return result;
        }

        Rect iniPos = pos;
        pos.x += EditorGUI.indentLevel * 16;
        pos.width = 32f;
        pos.height = controlsHeight;

        using (new EditorGUI.DisabledScope(_targets.Any(x => !x.CanManipulate()))) {
            void IgnoreRightMouseButtonClick() {
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && pos.Contains(Event.current.mousePosition)) {
                    Event.current.Use();
                }
            }

            IgnoreRightMouseButtonClick();
            if (_triggerButtonGuiContent == null) {
                _triggerButtonGuiContent = EditorGUIUtility.IconContent("PlayButton");
                _triggerButtonGuiContent.tooltip = "Triggers the animation. The resulting animation state depends on the animation type (simple, reversible, or infinite) and 'interruptionMode'.\n\n" +
                                                   "- Simple and infinite animations: plays the animation. If already playing, applies 'interruptionMode'\n\n" +
                                                   "- Reversible animations: toggles the direction.";
            }
            if (GUI.Button(pos, _triggerButtonGuiContent, EditorStyles.miniButton) && Event.current.button == 0) {
                bool wasPaused = PrimeTweenManager._isInspectorScrubbingPaused;
                PrimeTweenManager._isInspectorScrubbingPaused = false;
                foreach (var target in _targets) {
                    if (wasPaused) {
                        target.isPaused = false;
                    }
                    target.Trigger();
                }
                return result;
            }
            pos.x += pos.width;

            IgnoreRightMouseButtonClick();
            if (_pauseButtonGuiContent == null) {
                _pauseButtonGuiContent = EditorGUIUtility.IconContent("PauseButton");
                _pauseButtonGuiContent.tooltip = "Pause";
            }
            if (PrimeTweenManager.EnteredEditMode) {
                if (GUI.Toggle(pos, PrimeTweenManager._isInspectorScrubbingPaused, _pauseButtonGuiContent, EditorStyles.miniButton) != PrimeTweenManager._isInspectorScrubbingPaused && Event.current.button == 0) {
                    PrimeTweenManager._isInspectorScrubbingPaused = !PrimeTweenManager._isInspectorScrubbingPaused;
                    foreach (var target in _targets) {
                        target.isPaused = PrimeTweenManager._isInspectorScrubbingPaused;
                    }
                }
            } else {
                bool currentIsPaused = _targets.Any(x => x.isPaused);
                if (GUI.Toggle(pos, currentIsPaused, _pauseButtonGuiContent, EditorStyles.miniButton) != currentIsPaused && Event.current.button == 0) {
                    foreach (var target in _targets) {
                        target.isPaused = !currentIsPaused;
                    }
                }
            }
            pos.x += pos.width;

            IgnoreRightMouseButtonClick();
            if (_stateButtonGuiContent == null)
            {
                _stateButtonGuiContent = EditorGUIUtility.IconContent("Packages/com.kyrylokuzyk.primetween/Editor/Icons/state.png");
                _stateButtonGuiContent.tooltip = "Toggle animation state.\n\n" +
                                                 "- Simple animations: state is 'true' if an animation is currently playing.\n\n" +
                                                 "- Infinite animations: state is 'true' if an animation is currently playing and NOT being interrupted by 'interruptionMode'\n\n" +
                                                 "- Reversible animations ('isReversible' == true): state is 'true' if the animation is moving forward OR already at the end. Changing state changes animation direction.";
            }
            bool curState = _targets[0].state;
            if (GUI.Toggle(pos, curState, _stateButtonGuiContent, EditorStyles.miniButton) != curState && Event.current.button == 0) {
                bool wasPaused = PrimeTweenManager._isInspectorScrubbingPaused;
                PrimeTweenManager._isInspectorScrubbingPaused = false;
                foreach (var target in _targets) {
                    if (wasPaused) {
                        target.isPaused = false;
                    }
                    target.state = !curState;
                }
            }
            pos.x += pos.width + 2;

            float rightEdge = iniPos.x + iniPos.width;
            pos.width = rightEdge - pos.x - 6f;

            Event evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            switch (evt.GetTypeForControl(id)) {
                case EventType.MouseDown:
                    if (evt.button == 0) {
                        if (pos.Contains(evt.mousePosition)) {
                            _wasPausedOnMouseDown = PrimeTweenManager.EnteredEditMode ? PrimeTweenManager._isInspectorScrubbingPaused : _targets.Any(x => x.isPaused);
                            foreach (var target in _targets) {
                                target.isPaused = true;
                            }
                            UpdateProgress();
                            _isMouseDown = true;
                            GUIUtility.hotControl = id;
                            evt.Use();
                        }
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id && _isMouseDown) {
                        UpdateProgress();
                        GUI.changed = true;
                        evt.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id && _isMouseDown) {
                        foreach (var target in _targets) {
                            if (GetScrubbingProgress() < 0.01f) {
                                target.Reset(); // Reset instead of Stop to release potential MaterialPropertyBlock overrides on Renderer
                            } else {
                                target.isPaused = _wasPausedOnMouseDown;
                            }
                        }
                        _isMouseDown = false;
                        GUIUtility.hotControl = 0;
                        evt.Use();
                    }
                    break;
                case EventType.Repaint:
                    EditorGUIUtility.AddCursorRect(pos, MouseCursor.SlideArrow);

                    pos = new Rect(pos.x, pos.y + 0, pos.width, pos.height - 2);
                    float color = (EditorGUIUtility.isProSkin ? 20f : 90f) / 255f;
                    EditorGUI.DrawRect(pos, new Color(color, color, color, 1f));

                    var firstTarget = _targets[0];
                    float progress;
                    if (firstTarget.isAlive) {
                        if (firstTarget.IsInfinite()) {
                            progress = firstTarget.progress;
                            if (firstTarget.cycleMode != Sequence.SequenceCycleMode.Restart && firstTarget._sequence.cyclesDone % 2 != 0) {
                                progress = 1f - progress;
                            }
                        } else {
                            progress = firstTarget.progressTotal;
                        }
                    } else {
                        progress = firstTarget.state ? 1f : 0f;
                    }
                    EditorGUI.DrawRect(new Rect(pos.x + pos.width * progress, pos.y, 2f, pos.height), Color.white);
                    if (_currentAnimation?.isAlive == true) {
                        GUI.changed = true;
                    }

                    // Draw total duration on the right side of the slider
                    if (_totalDurationStyle == null) {
                        _totalDurationStyle = new GUIStyle(EditorStyles.boldLabel) {
                            alignment = TextAnchor.MiddleRight,
                            clipping = TextClipping.Overflow,
                            normal = new GUIStyleState { textColor = Color.white, },
                            hover = new GUIStyleState { textColor = Color.white, },
                        };
                    }
                    var durationLabelRect = new Rect(pos.xMax - 44f, pos.y, 40f, pos.height);
                    if (PrimeTweenManager.HasInstance || PrimeTweenManager.EnteredEditMode) {
                        GUI.Label(durationLabelRect, $"{PrimeTweenManager.Instance.currentAnimationDurationOrZero:0.0#}s", _totalDurationStyle);
                    }
                    break;
            }

            void UpdateProgress() {
                float progress = GetScrubbingProgress();
                foreach (var target in _targets) {
                    if (target.cycles == -1) {
                        target.PlayIfNotAlive();
                        target.progress = Mathf.Min(progress, 0.999f);
                    } else {
                        target.SetProgressTotal(progress, false);
                    }
                }
            }

            float GetScrubbingProgress() => Mathf.Clamp01((evt.mousePosition.x - pos.x + 1f) / pos.width);
        }
        return result;
    }

    internal static float ProcessAnimationDataAndReturnTotalDuration(TweenAnimation animation, [CanBeNull] ref List<PrimeTweenManager.CurrentAnimationData> outResult) {
        var animations = animation.animations;
        if (outResult != null) {
            outResult.Clear();
            for (int i = 0; i < animations.Count; i++) {
                outResult.Add(default);
            }
        }

        float startTime = 0f;
        float totalDuration = 0f;
        float defaultProgressTotal = !animation.isAlive && animation.state ? 1f : 0f;
        for (int i = 0; i < animations.Count; i++) {
            Data data = animations[i];
            switch (data.operation) {
                case TweenAnimation.Operation.Disabled:
                    break;
                case TweenAnimation.Operation.Insert:
                    startTime = data.startTime;
                    break;
                case TweenAnimation.Operation.Chain:
                    startTime = totalDuration;
                    break;
                case TweenAnimation.Operation.Group:
                    break;
                default: throw new Exception();
            }
            float duration = 0f;
            switch (data.tweenType) {
                case TweenType.TweenAnimationComponent:
                    if (data.targets?.FirstOrDefault() is TweenAnimationComponent animationComponent && animationComponent.animation is TweenAnimation childAnimation && childAnimation != animation) {
                        Assert.AreNotEqual(childAnimation, animation);
                        List<PrimeTweenManager.CurrentAnimationData> nullData = null;
                        duration = ProcessAnimationDataAndReturnTotalDuration(childAnimation, ref nullData);
                    }
                    break;
                case TweenType.Disabled:
                case TweenType.Callback:
                    break;
                default:
                    duration = data.duration;
                    break;
            }
            if (Utils.CanHaveCycles(data.tweenType)) {
                duration *= Math.Max(1, data.cycles);
            }
            if (outResult != null) {
                outResult[i] = new PrimeTweenManager.CurrentAnimationData { startTime = startTime, duration = duration, progressTotal = defaultProgressTotal };
            }
            totalDuration = Math.Max(totalDuration, startTime + duration);
        }

        if (outResult != null) {
            if (animation.isAlive) {
                foreach (var child in animation._sequence.GetSelfChildren()) {
                    int i = child.indexInTweenAnimation;
                    if (i >= 0) { // when resetOnCompletion is enabled, TweenAnimation adds ChainCallback to restore the state on completion but doesn't set the indexInTweenAnimation
                        if (i < outResult.Count) {
                            var data = outResult[i];
                            data.progressTotal = new Tween(child).progressTotal;
                            outResult[i] = data;
                        }
                    }
                }
            }
        }

        return totalDuration;
    }

    internal static bool FindSelfOrCircularReference(TweenAnimationComponent current, TweenAnimationComponent origin, int depth = 0) {
        if (depth > 32) {
            return true;
        }
        var animations = current.animation?.animations;
        if (animations != null) {
            foreach (var data in animations) {
                if (data.tweenType == TweenType.TweenAnimationComponent && data.targets?.FirstOrDefault() is TweenAnimationComponent child) {
                    if (child == origin) {
                        return true;
                    }
                    if (FindSelfOrCircularReference(child, origin, depth + 1)) {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    internal float DrawContents(Rect pos, SerializedProperty prop, bool draw) {
        if (ValueContainerStartEndPropDrawer._endValueControlIds != null) {
            ValueContainerStartEndPropDrawer._endValueControlIds.Clear();
        }
        string propertyPath = prop.propertyPath;
        if (!_targetsCache.TryGetValue(propertyPath, out _targets)) {
            _targets = prop.GetParentObjects<TweenAnimation>();
            // Debug.Log($"{string.Join(", ", _targets.Select(x => x.GetHashCode()))} this:{GetHashCode()}");
            _targetsCache.Add(propertyPath, _targets);
        }

        if (PrimeTweenManager.HasInstance || PrimeTweenManager.EnteredEditMode) {
            TweenAnimation firstAnimation = _targets.FirstOrDefault();
            var manager = PrimeTweenManager.Instance;
            _currentAnimation = firstAnimation;
            if (Event.current.type == EventType.Repaint) {
                if (firstAnimation != null) {
                    ref var currentAnimationData = ref manager.currentAnimationData;
                    Assert.IsNotNull(currentAnimationData);
                    manager.currentAnimationDurationOrZero = ProcessAnimationDataAndReturnTotalDuration(firstAnimation, ref currentAnimationData);
                } else {
                    manager.currentAnimationDurationOrZero = 0f;
                }
            }
        }

        float height = 0f;
        float controlsHeight = DrawControls(pos, draw);
        AddHeight(controlsHeight);
        using (new EditorGUI.DisabledScope(TweenAnimation.isPreviewing || _targets.Any(x => !x.CanManipulate()))) {
            prop.NextVisible(nameof(TweenAnimation.animations), enterChildren: true);
            if (draw && Event.current.type == EventType.Repaint) {
                SaveStartValues(prop);
            }

            {
                // Cache height only when EditorGUI.GetPropertyHeight() returns two same values in a row. This prevents one-frame flickering caused by the ReorderableList height cache bug when the tooltip appears/disappears over fields in inspector.
                float listHeight = EditorGUI.GetPropertyHeight(prop, true);
                if (_targetsCache.Count <= 1) {
                    if (_cachedListHeight == 0f || listHeight == _prevListHeight) {
                        _cachedListHeight = listHeight;
                    } /*else {
                        Debug.Log($"discard new height to prevent flickering {_currentAnimation.GetHashCode()} {_targets.Length} {prop.propertyPath} listHeight:{listHeight}");
                    }*/
                    _prevListHeight = listHeight;
                    listHeight = _cachedListHeight;
                }

                pos.height = listHeight;
                if (draw) EditorGUI.PropertyField(pos, prop, null, true);
                AddHeight(listHeight + EditorGUIUtility.standardVerticalSpacing);
            }

            NextPropertyField(nameof(TweenAnimation.isReversible));
            bool isReversible = prop.boolValue;

            NextProperty(nameof(TweenAnimation.interruptionMode));
            var copy = prop.Copy();
            copy.NextVisible(nameof(TweenAnimation.cycles));
            int cycles = copy.intValue;
            if (draw) {
                if (_interruptionModeGuiContent == null) {
                    _interruptionModeGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(TweenAnimation.interruptionMode)));
                }
                using (var scope = new CustomPropertyScope(pos, _interruptionModeGuiContent, prop)) {
                    int newVal = (int)(TweenAnimation.InterruptionMode)EditorGUI.EnumPopup(pos, scope.content, (TweenAnimation.InterruptionMode)prop.intValue, x => {
                        var mode = (TweenAnimation.InterruptionMode)x;
                        if (cycles == -1) {
                            if (mode == TweenAnimation.InterruptionMode.Complete) {
                                return false;
                            }
                        } else if (isReversible) {
                            if (mode == TweenAnimation.InterruptionMode.Reset) {
                                return false;
                            }
                        }
                        return true;
                    });
                    if (scope.EndChangeCheck()) {
                        prop.intValue = newVal;
                    } else {
                        var interruptionMode = (TweenAnimation.InterruptionMode)prop.intValue;
                        if (TweenAnimation.SanitiseInterruptionMode(isReversible, cycles, ref interruptionMode)) {
                            prop.SetIntChecked((int)interruptionMode);
                        }
                    }
                }
            }
            AddSingleLineHeight();

            NextPropertyField(nameof(TweenAnimation.cycles));
            cycles = prop.intValue;
            if (TweenAnimation.SanitiseCycles(isReversible, ref cycles)) {
                prop.SetIntChecked(cycles);
            }

            NextProperty(nameof(TweenAnimation.cycleMode));
            if (draw) {
                if (_cycleModeGuiContent == null) {
                    _cycleModeGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(TweenAnimation.cycleMode)));
                }
                if (cycles != 1 || isReversible) {
                    using (var scope = new CustomPropertyScope(pos, _cycleModeGuiContent, prop)) {
                        int newVal = (int)(Sequence.SequenceCycleMode)EditorGUI.EnumPopup(pos, scope.content, (Sequence.SequenceCycleMode)prop.intValue, x => {
                            if (isReversible && (Sequence.SequenceCycleMode)x == Sequence.SequenceCycleMode.Restart) {
                                return false;
                            }
                            return true;
                        });
                        if (scope.EndChangeCheck()) {
                            prop.intValue = newVal;
                        } else {
                            var cycleMode = (Sequence.SequenceCycleMode)prop.intValue;
                            if (TweenAnimation.SanitiseCycleMode(isReversible, ref cycleMode)) {
                                prop.SetIntChecked((int)cycleMode);
                            }
                        }
                    }
                } else {
                    using (new EditorGUI.DisabledScope(true)) {
                        EditorGUI.LabelField(pos, _cycleModeGuiContent);
                    }
                }
            }
            AddSingleLineHeight();

            AddHeight(EditorGUIUtility.standardVerticalSpacing * 4);
            NextPropertyField(nameof(TweenAnimation.ignoreDuplicateTrigger));

            NextProperty(nameof(TweenAnimation.resetOnCompletion));
            if (draw) {
                if (_resetOnCompletionGuiContent == null) {
                    _resetOnCompletionGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(TweenAnimation.resetOnCompletion)));
                }
                bool canResetOnCompletion = _targets.Count(x => x.CanResetOnComplete()) == _targets.Length;
                if (canResetOnCompletion) {
                    EditorGUI.PropertyField(pos, prop, _resetOnCompletionGuiContent);
                } else {
                    using (new EditorGUI.DisabledScope(true)) {
                        EditorGUI.LabelField(pos, _resetOnCompletionGuiContent);
                    }
                }
            }
            AddSingleLineHeight();

            NextPropertyField(nameof(TweenAnimation.sequenceEase));
            if (prop.intValue == (int)Ease.Custom && prop.SetIntChecked((int)Ease.Linear)) {
                Debug.LogWarning($"{ObjectNames.NicifyVariableName(nameof(TweenAnimation.sequenceEase))} doesn't support Ease.{nameof(Ease.Custom)}, setting to Ease.{nameof(Ease.Linear)}.");
            }
            NextPropertyField(nameof(TweenAnimation.useUnscaledTime));
            NextPropertyField(nameof(TweenAnimation._updateType));
            NextPropertyField(nameof(TweenAnimation._timeScale));
            if (draw) {
                TweenSettingsPropDrawer.ClampProperty(prop, 1f, TweenAnimation.minTimeScale);
            }

            prop.Next(nameof(TweenAnimation.context));
            if (!prop.serializedObject.isEditingMultipleObjects) {
                prop.SetObjectReferenceChecked(prop.serializedObject.targetObject);
            }
        }
        return height;

        void NextPropertyField(string expectedName) {
            NextProperty(expectedName);
            PropertyField();
        }
        void NextProperty(string expectedName, bool enterChildren = false) {
            prop.NextVisible(expectedName, enterChildren);
        }
        void PropertyField(GUIContent guiContent = null, bool includeChildren = false, bool isMultiLine = false) {
            float propertyHeight = isMultiLine ? EditorGUI.GetPropertyHeight(prop, includeChildren) : EditorGUIUtility.singleLineHeight;
            pos.height = propertyHeight;
            if (draw) EditorGUI.PropertyField(pos, prop, guiContent, includeChildren);
            AddHeight(propertyHeight + EditorGUIUtility.standardVerticalSpacing);
        }
        void AddHeight(float h) {
            pos.y += h;
            height += h;
        }
        void AddSingleLineHeight() => AddHeight(EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
    }

    /// Save start values.
    /// If there is a previous animation with the same target and tween type, use endValue value of that animation as the startValue.
    /// Else, read the current value from getter and save it to startValue.
    void SaveStartValues(SerializedProperty prop) {
        // Populate startValue automatically only in Edit Mode. But at runtime, always use the saved value from Edit Mode.
        if (PrimeTweenManager.EnteredEditMode
            && !TweenAnimation.isPreviewing
            ) {
            bool isEndValueHighlighted = TweenAnimation._endValueHighlightData.animation != null;
            endValues.Clear();
            for (int i = 0; i < prop.arraySize; i++) {
                var el = prop.GetArrayElementAtIndex(i);
                el.NextVisible(nameof(Data.operation), true);
                if (el.hasMultipleDifferentValues) {
                    continue;
                }
                TweenAnimation.Operation operation = (TweenAnimation.Operation)el.intValue;
                if (operation == TweenAnimation.Operation.Disabled) {
                    continue;
                }
                el.NextVisible(nameof(Data.startTime));
                el.NextVisible(nameof(Data.tweenType));
                if (el.hasMultipleDifferentValues) {
                    continue;
                }
                TweenType tweenType = (TweenType)el.intValue;
                if (Data.IsCustomTweenType(tweenType)
                    || tweenType == TweenType.Disabled
                    || Utils.IsShake(tweenType)
                    || tweenType == TweenType.TweenAnimationComponent
                    ) {
                    continue;
                }
                el.NextVisible(nameof(Data.targets));
                UnityEngine.Object target = el.arraySize > 0 ? el.GetArrayElementAtIndex(0).objectReferenceValue : null;
                Type targetType;
                try {
                    targetType = Utils.TweenTypeToTweenData(tweenType).Item2;
                } catch {
                    return;
                }
                if (tweenType != TweenType.GlobalTimeScale) {
                    if (target == null || targetType == null || !targetType.IsAssignableFrom(target.GetType())) {
                        continue;
                    }
                }
                el.NextVisible(nameof(Data.stringParam));
                string stringParam = el.stringValue;
                el.NextVisible(nameof(Data._customData));
                el.NextVisible(nameof(Data.boolParam));
                if (el.hasMultipleDifferentValues) {
                    continue;
                }
                bool hasStartValue = el.boolValue;
                el.NextVisible(nameof(Data.callbackDirectionMode));
                el.NextVisible(nameof(Data.startValue));

                TweenAnimation.ValueWrapper? startValue = null;
                if (!hasStartValue) {
                    if (endValues.TryGetValue((tweenType, target), out var prevEndValue)) {
                        if (operation == TweenAnimation.Operation.Chain) {
                            // Debug.LogWarning($"{i}: take autoStartValue from prevEndValue:{prevEndValue}");
                            startValue = prevEndValue;
                        }
                    } else {
                        // this check protects mixing different TweenTypes current values. For example, if we're currently editing endValue of LocalPosition, then the next Position animation should not save the current value as startValue
                        if (!isEndValueHighlighted) {
                            startValue = TweenAnimation.GetCurrentValue(operation, target, tweenType, stringParam);
                            // Debug.LogWarning($"{i}: take autoStartValue from GetCurrentValue:{autoStartValue}");
                        }
                    }
                }

                el.NextVisible(nameof(TweenAnimation.ValueWrapper.x), enterChildren: true);
                if (startValue.HasValue) {
                    for (int j = 0; j < 4; j++) {
                        if (j != 0) {
                            el.NextVisible(false);
                        }
                        float newVal = (float)Math.Round(startValue.Value[j], 3, MidpointRounding.AwayFromZero);
                        if (el.floatValue != newVal) {
                            // Debug.LogWarning($"{i}: {tweenType} start value changed at index {j} from {el.floatValue} to {newVal}");
                            el.floatValue = newVal;
                        }
                    }
                } else {
                    TweenAnimation.ValueWrapper serializedStartValue = default;
                    for (int j = 0; j < 4; j++) {
                        if (j != 0) {
                            el.NextVisible(false);
                        }
                        serializedStartValue[j] = el.floatValue;
                    }
                    startValue = serializedStartValue;
                }

                el.NextVisible(nameof(Data.endValue));
                el.NextVisible(nameof(TweenAnimation.ValueWrapper.x), enterChildren: true);
                TweenAnimation.ValueWrapper endValue = default;
                for (int j = 0; j < 4; j++) {
                    if (j != 0) {
                        el.NextVisible(false);
                    }
                    endValue[j] = el.floatValue;
                }

                el.NextVisible(nameof(Data.duration));
                el.NextVisible(nameof(Data.ease));
                el.NextVisible(nameof(Data.customEase));
                el.NextVisible(nameof(Data.cycles));
                int cycles = el.intValue;
                el.NextVisible(nameof(Data.cycleMode));
                CycleMode cycleMode = (CycleMode)el.intValue;

                if (Utils.CanHaveCycles(tweenType)) {
                    if ((cycleMode == CycleMode.Rewind || cycleMode == CycleMode.Yoyo)
                        && cycles > 1
                        && cycles % 2 == 0
                       ) {
                        endValues[(tweenType, target)] = startValue.Value;
                    } else if (cycleMode == CycleMode.Incremental) {
                        endValues[(tweenType, target)] = Vector4.LerpUnclamped(startValue.Value.vector4, endValue.vector4, cycles).ToContainer();
                    } else {
                        endValues[(tweenType, target)] = endValue;
                    }
                }
            }
        }
    }

    float DrawProperty(Rect pos, SerializedProperty prop, bool draw) {
        float height = 0f;

        if (_propNameGuiContent == null) {
            _propNameGuiContent = new GUIContent(prop.displayName);
        }

        PropertyField(_propNameGuiContent);
        if (prop.isExpanded) {
            EditorGUI.indentLevel++;
            float contentsHeight = DrawContents(pos, prop, draw);
            AddHeight(contentsHeight);
            EditorGUI.indentLevel--;
        }
        return height;

        void PropertyField(GUIContent guiContent = null) {
            float propertyHeight = EditorGUIUtility.singleLineHeight;
            pos.height = propertyHeight;
            if (draw) EditorGUI.PropertyField(pos, prop, guiContent);
            AddHeight(propertyHeight + EditorGUIUtility.standardVerticalSpacing);
        }
        void AddHeight(float h) {
            pos.y += h;
            height += h;
        }
    }
}

/// https://discussions.unity.com/t/a-simple-way-to-access-the-class-from-the-property-drawer/900422/9
internal static class SerializedPropertyUtils {
    /// <summary>
    /// Retrieves the parent as an object from the specified SerializedProperty.
    /// </summary>
    /// <param name="prop">The SerializedProperty to get the parent object from.</param>
    /// <returns>
    /// The parent object of the specified SerializedProperty.
    /// </returns>
    [NotNull]
    internal static T[] GetParentObjects<T>(this SerializedProperty prop) where T : class {
        // Debug.Log($"GetParentObjects");
        return prop.serializedObject.targetObjects
            .Select(targetObject => {
                string propertyPath = prop.propertyPath;
                object parent = GetObjectFromPropertyPath(propertyPath, targetObject);
                var context = targetObject;
                if (parent == null || !(parent is T)) {
                    Debug.LogError($"parent not found {propertyPath} {prop} {context.name}");
                } else {
                    // Debug.Log($"parent found {propertyPath} {prop} {context.name} instanceId:{context.GetInstanceID()}, hashCode:{parent.GetHashCode()}");
                }
                return parent as T;
            })
            .Where(parent => parent != null)
            .ToArray();
    }

    static object GetObjectFromPropertyPath(this string propertyPath, object root) {
        var elements = propertyPath.Replace(".Array.data[", "[").Split('.');
        var obj = root;
        foreach (var e in elements) {
            if (e.Contains("[")) {
                // handle arrays
                var eName = e.Substring(0, e.IndexOf("[", StringComparison.Ordinal));
                if (e.IndexOf("[", StringComparison.Ordinal) < 0 ||
                    e.IndexOf("[", StringComparison.Ordinal) > e.Length)
                    continue;

                int i = Convert.ToInt32(e.Substring(e.IndexOf("[", StringComparison.Ordinal)).Replace("[", "").Replace("]", ""));
                obj = GetMemberValue(obj, eName);
                if (obj is IList l && i < l.Count) {
                    obj = l[i];
                } else {
                    return null;
                }
            } else {
                obj = GetMemberValue(obj, e);
                if (obj == null)
                    return null;
            }
        }

        return obj;
    }

    private static object GetMemberValue(object source, string name) {
        if (source == null)
            return null;

        // Walk up the base type hierarchy because Type.GetField/GetProperty with BindingFlags.NonPublic
        // doesn't return private members declared in base classes.
        var type = source.GetType();
        while (type != null) {
            const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            var f = type.GetField(name, FLAGS);
            if (f != null) return f.GetValue(source);

            var p = type.GetProperty(name, FLAGS);
            if (p != null) return p.GetValue(source, null);

            type = type.BaseType;
        }
        return null;
    }
}

[CustomPropertyDrawer(typeof(Data))]
internal class TweenAnimationDataPropDrawer : PropertyDrawer {
    internal const int numEnums = 131;

    static GUIContent[] _enumNamesSorted;
    static (int sortedIndexToEnum, int enumToSortedIndex)[] _enumIndexMappings;

    readonly GUIContent _onValueChangeGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(ColdData.onValueChange)));
    readonly GUIContent _materialPropertyNameGuiContent = new GUIContent("Property Name");
    readonly GUIContent _tweenTypeGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(Data.tweenType)));
    readonly GUIContent _targetGuiContent = new GUIContent("Target");
    readonly GUIContent _targetsGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(Data.targets)));
    readonly GUIContent _emptyLabel = new GUIContent(" ");
    readonly GUIContent _strengthFactorGuiContent = new GUIContent("Strength Factor");
    readonly GUIContent _warnIfTargetDestroyedGuiContent = new GUIContent("Warn If Target Destroyed");

    readonly GUIContent[] _xyzLabels = {
        new GUIContent("X"),
        new GUIContent("Y"),
        new GUIContent("Z")
    };
    readonly GUIContent _startValueGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(TweenSettings<float>.startValue)));
    readonly GUIContent _endValueGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(TweenSettings<float>.endValue)));
    readonly GUIContent _shakeStrengthGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(ShakeSettings.strength)));
    readonly GUIContent _shakeFrequencyGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(ShakeSettings.frequency)));
    readonly GUIContent _shakeEnableFalloffGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(ShakeSettings.enableFalloff)));
    readonly GUIContent _shakeFalloffEaseGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(ShakeSettings.falloffEase)));
    readonly GUIContent _shakeAsymmetryGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(ShakeSettings.asymmetry)));
    readonly GUIContent _isReversedGuiContent = new GUIContent("Is Reversed", "When enabled, the nested TweenAnimationComponent will play in reverse.");
    readonly GUIContent _cyclesGuiContent = new GUIContent(ObjectNames.NicifyVariableName(nameof(Data.cycles)), "The number of repetitions.");

    readonly StringBuilder _sb = new StringBuilder();
    readonly StringBuilder _eventNamesSb = new StringBuilder();
    bool _didCheckCircularReference;
    readonly List<UnityEngine.Object> _filteredTargetsCache = new List<UnityEngine.Object>();

    const float extraCellSpacing = 6;

    public override float GetPropertyHeight([NotNull] SerializedProperty prop, GUIContent label) {
        bool isExpanded = prop.isExpanded;
        float height = DrawProperty(default, prop, false); // always call DrawProperty to update headers
        return isExpanded ? height : EditorGUIUtility.singleLineHeight + extraCellSpacing;
    }

    public override void OnGUI(Rect pos, [NotNull] SerializedProperty prop, GUIContent propLabel) {
        DrawProperty(pos, prop, true);
    }

    float DrawProperty(Rect pos, SerializedProperty prop, bool draw) {
        try {
            return DrawPropertyInternal(pos, prop, draw);
        } catch (ExitGUIException) {
            throw;
        } catch (Exception e) {
            Debug.LogException(e);
            throw;
        }
    }

    float DrawPropertyInternal(Rect pos, SerializedProperty prop, bool draw) {
        if (draw && Event.current.type == EventType.Repaint) {
            Rect bg = pos;
            bg.x -= 12f;
            bg.width += 18f;
            bg.y -= 1f;
            float backgroundColor = (EditorGUIUtility.isProSkin ? 65f : 200f) / 255;
            EditorGUI.DrawRect(bg, new Color(backgroundColor, backgroundColor, backgroundColor, 1f));
        }

        pos.height = EditorGUIUtility.singleLineHeight;
        float height = extraCellSpacing;

        // progress bar
        int arrayIndex = GetArrayIndex(prop.propertyPath);
        if (draw
            && arrayIndex != -1
            && (PrimeTweenManager.HasInstance || PrimeTweenManager.EnteredEditMode)
            && Event.current.type == EventType.Repaint
            ) {
            var manager = PrimeTweenManager.Instance;
            var currentAnimationData = manager.currentAnimationData;
            float durationTotal = manager.currentAnimationDurationOrZero;
            if (durationTotal != 0f && arrayIndex < currentAnimationData.Count) {
                Rect r = pos;
                const float leftPadding = 37f;
                r.x += leftPadding;
                r.width -= leftPadding;
                r.y += 18f;
                r.height = 2.0f;

                float color = EditorGUIUtility.isProSkin ? 0.16f : 0.7f;
                EditorGUI.DrawRect(r, new Color(color, color, color, 1f));

                var animationData = currentAnimationData[arrayIndex];
                float startTime = animationData.startTime;
                r.x += r.width * (startTime / durationTotal);
                r.width = Mathf.Max(6, r.width * (animationData.duration / durationTotal));
                color = EditorGUIUtility.isProSkin ? 0.5f : 0.35f;
                EditorGUI.DrawRect(r, new Color(color, color, color, 1f));

                r.width *= animationData.progressTotal;
                EditorGUI.DrawRect(r, Color.white);
            }
        }

        // header
        TweenAnimation.HeaderData header = default;
        var currentAnimation = TweenAnimationPropDrawer._currentAnimation;
        if (arrayIndex != -1) {
            if (currentAnimation != null) {
                ref var headers = ref currentAnimation._headers;
                if (headers == null || headers.Length < arrayIndex + 1) {
                    int newSize = Math.Max(headers?.Length * 2 ?? 8, arrayIndex + 1);
                    Array.Resize(ref headers, newSize);
                }
                header = headers[arrayIndex];
            }
        }
        if (draw) {
            EditorGUI.PropertyField(pos, prop, prop.hasMultipleDifferentValues ? GUIContent.none : header.guiContent);
        }
        MoveToNextLine();
        float? foldedHeight = null;
        if (!prop.isExpanded) {
            draw = false;
            foldedHeight = height;
        }

        pos.y += extraCellSpacing;
        pos.x += 15; // using EditorGUI.indentLevel breaks the toggle in ValueContainerStartEndPropDrawer
        pos.width -= 15;

        Next(nameof(Data.operation), true);
        var operation = (TweenAnimation.Operation)prop.intValue;
        bool isInsert = operation == TweenAnimation.Operation.Insert;
        PropertyField();

        using (new EditorGUI.DisabledScope(operation == TweenAnimation.Operation.Disabled)) {
            Next(nameof(Data.startTime));
            float insertionTime = 0f;
            if (isInsert) {
                PropertyField();
                if (draw && prop.floatValue < 0f) {
                    prop.SetFloatChecked(0f);
                }
                insertionTime = prop.floatValue;
            }

            Next(nameof(Data.tweenType));
            if (_enumNamesSorted == null) {
                TweenType[] enumValues = Enum.GetValues(typeof(TweenType)) as TweenType[];
                int count = enumValues.Length;
                Assert.IsTrue(count <= numEnums); // CustomDouble is gated by the experimental define, so enumValues can be less than numEnums
                var tempEnums = new (int enumValue, GUIContent name)[count];
                _enumNamesSorted = new GUIContent[count];
                _enumIndexMappings = new (int sortedIndexToEnum, int enumToSortedIndex)[numEnums];

                string[] prefixes = { "Text", "UI", "Camera", "Rigidbody", "Light", "Audio", "MaterialPropertyBlock", "Material", "Custom", "Shake", "LocalEulerAngles", "LocalPosition", "Position", "Scale" };
                for (int i = 0; i < count; i++) {
                    TweenType enumValue = enumValues[i];
                    TweenType filtered = Filter(enumValue);
                    string tooltip = null;
                    if (Utils.TweenTypeToTweenData(filtered).Item2 == typeof(Renderer)) {
                        tooltip = Constants.materialPropBlockTooltip;
                    }
                    string enumName = ObjectNames.NicifyVariableName(GetEnumName(filtered));
                    tempEnums[i] = ((int)enumValue, name: new GUIContent(enumName, tooltip));
                    TweenType Filter(TweenType x) {
                        (PropType, Type) tweenTypeData;
                        try {
                            tweenTypeData = Utils.TweenTypeToTweenData(x);
                        } catch {
                            return TweenType.Disabled;
                        }
                        #if UI_ELEMENTS_MODULE_INSTALLED
                        if (typeof(UnityEngine.UIElements.ITransform).IsAssignableFrom(tweenTypeData.Item2)) {
                            return TweenType.Disabled;
                        }
                        #endif
                        switch (x) {
                            case TweenType.ShakeLocalRotation:
                                return x;
                            case TweenType.MainSequence:
                            case TweenType.NestedSequence:
                            case TweenType.TweenTimeScale:
                            case TweenType.TweenTimeScaleSequence:
                            case TweenType.TweenAwaiter:
                            // Animating Time.timeScale requires 'useUnscaledTime' to animate it correctly. But this makes TweenAnimation too confusing to use: it's no longer allowed to nest such animations without propagating the useUnscaledTime to all parent TweenAnimationComponents.
                            case TweenType.GlobalTimeScale:
                                return TweenType.Disabled;
                        }
                        if (tweenTypeData.Item1 == PropType.Quaternion || tweenTypeData.Item1 == PropType.Double) {
                            return TweenType.Disabled;
                        }
                        return x;
                    }

                    string GetEnumName(TweenType x) {
                        switch (x) {
                            case TweenType.ColorSpriteRenderer:
                                return "Color/SpriteRenderer";
                            case TweenType.UIColorGraphic:
                                return "Color/Graphic (Image, Text, RawImage)";
                            case TweenType.UIColorShadow:
                                return "Color/Shadow (Outline)";

                            case TweenType.AlphaSpriteRenderer:
                                return "Alpha/SpriteRenderer";
                            case TweenType.UIAlphaGraphic:
                                return "Alpha/Graphic (Image, Text, RawImage)";
                            case TweenType.UIAlphaShadow:
                                return "Alpha/Shadow (Outline)";
                            case TweenType.UIAlphaCanvasGroup:
                                return "Alpha/CanvasGroup";
                        }

                        string enumStr = x.ToString();
                        _sb.Clear();
                        foreach (string prefix in prefixes) {
                            if (enumStr.StartsWith(prefix, StringComparison.Ordinal)) {
                                int prefixLength = prefix.Length;
                                _sb.Append(prefix);

                                if (enumStr != prefix) {
                                    _sb.Append('/');
                                    if (enumStr.Contains("Graphic")) {
                                        _sb.Append(enumStr, prefixLength, enumStr.Length - prefixLength).Append(" (Image, Text, RawImage)");
                                    } else if (x == TweenType.UIEffectDistance) {
                                        _sb.Append(enumStr, prefixLength, enumStr.Length - prefixLength).Append(" (Shadow, Outline)");
                                    } else {
                                        _sb.Append(enumStr, prefixLength, enumStr.Length - prefixLength);
                                    }
                                }
                                return _sb.ToString();
                            }
                        }
                        return enumStr;
                    }
                }

                Array.Sort(tempEnums, (a, b) => {
                    if (a.enumValue == (int) TweenType.Disabled) return -1; // Disabled always first
                    if (b.enumValue == (int) TweenType.Disabled) return 1;
                    return string.Compare(a.name.text, b.name.text, StringComparison.Ordinal);
                });

                for (int i = 0; i < count; i++) {
                    (int enumValue, GUIContent name) = tempEnums[i];
                    _enumNamesSorted[i] = name;
                    _enumIndexMappings[i].sortedIndexToEnum = enumValue;
                    _enumIndexMappings[enumValue].enumToSortedIndex = i;
                }
            }
            bool didTweenTypeChange = false;
            if (draw) {
                Assert.IsNotNull(_tweenTypeGuiContent);
                using (var scope = new CustomPropertyScope(pos, _tweenTypeGuiContent, prop)) {
                    int intVal = prop.intValue;
                    int currentSortedIndex = intVal >= 0 && intVal < _enumIndexMappings.Length ? _enumIndexMappings[intVal].enumToSortedIndex : 0;
                    int newSortedIndex = EditorGUI.Popup(pos, scope.content, currentSortedIndex, _enumNamesSorted);
                    if (scope.EndChangeCheck()) {
                        int newVal = _enumIndexMappings[newSortedIndex].sortedIndexToEnum;
                        if (prop.intValue != newVal) {
                            didTweenTypeChange = true;
                            prop.intValue = newVal;
                        }
                    }
                }
            }
            MoveToNextLine();

            TweenType tweenType = (TweenType)prop.intValue;
            (PropType, Type) tweenData;
            try {
                tweenData = Utils.TweenTypeToTweenData(tweenType);
            } catch {
                Debug.LogError($"Invalid tween type {tweenType} for {prop.propertyPath}. Please install necessary packages or use a newer version of Unity.");
                return height;
            }
            bool isShake = Utils.IsShake(tweenType);

            float duration = -1f;
            string targetName = null;
            var invalidInputColor = EditorGUIUtility.isProSkin ? new Color(2f, 0.9f, 0.9f, 1f) : new Color(1f, 0.9f, 0.9f, 1f);
            object targetMaterialOrRenderer = null;
            {
                // p1 todo support drag and drop
                Next(nameof(Data.targets));
                _filteredTargetsCache.Clear();
                Type targetType = tweenData.Item2;
                if (targetType != null) {
                    if (draw) EditorGUI.LabelField(pos, prop.arraySize > 1 ? _targetsGuiContent : _targetGuiContent);
                    if (prop.arraySize == 0) {
                        prop.InsertArrayElementAtIndex(0);
                        if (AutoPopulateTargetReference(targetType, tweenType, prop) is UnityEngine.Object comp) {
                            prop.Next("Array", true);
                            prop.Next("size", true);
                            prop.Next("data");
                            prop.SetObjectReferenceChecked(comp);
                            return height;
                        }
                    }
                    bool canHaveMultipleTargets = tweenType != TweenType.TweenAnimationComponent && tweenType != TweenType.ShakeCamera;
                    if (!canHaveMultipleTargets && !prop.SetArraySizeChecked(1)) {
                        return height;
                    }
                    var arrayProp = prop.Copy();
                    prop.Next("Array", true);
                    prop.Next("size", true);
                    for (int i = 0; i < arrayProp.arraySize; i++) {
                        prop.Next("data");
                        var el = prop;
                        Rect targetPropPos = canHaveMultipleTargets ? new Rect(pos.x, pos.y, pos.width - 25f, EditorGUIUtility.singleLineHeight) : pos;
                        UnityEngine.Object objectReferenceValue = el.objectReferenceValue;
                        if (tweenType == TweenType.TweenAnimationComponent) {
                            if (!_didCheckCircularReference) {
                                _didCheckCircularReference = true;
                                if (objectReferenceValue == el.serializedObject.targetObject
                                    || (objectReferenceValue is TweenAnimationComponent tac && TweenAnimationPropDrawer.FindSelfOrCircularReference(tac, tac))
                                    ) {
                                    Debug.LogWarning(TweenAnimationComponent.selfReferenceError);
                                    el.objectReferenceValue = null;
                                    return height;
                                }
                            }
                        }
                        if (draw) {
                            Color origColor = GUI.backgroundColor;
                            if (objectReferenceValue == null) {
                                GUI.backgroundColor = invalidInputColor;
                            }
                            using (var scope = new CustomPropertyScope(targetPropPos, _emptyLabel, el)) {
                                var newVal = EditorGUI.ObjectField(targetPropPos, scope.content, objectReferenceValue, targetType, true);
                                if (targetMaterialOrRenderer == null) {
                                    targetMaterialOrRenderer =
                                        targetType == typeof(Material) ? newVal as Material
                                        : targetType == typeof(Renderer) ? newVal as Renderer
                                        : (object)null;
                                }
                                if (scope.EndChangeCheck()) {
                                    el.objectReferenceValue = newVal;
                                    if (tweenType == TweenType.TweenAnimationComponent) {
                                        _didCheckCircularReference = false;
                                        return height; // early return to check self and circular reference again
                                    }
                                }
                            }
                            GUI.backgroundColor = origColor;
                        }

                        if (objectReferenceValue != null) {
                            if (targetType.IsAssignableFrom(objectReferenceValue.GetType())) {
                                _filteredTargetsCache.Add(objectReferenceValue);
                                if (string.IsNullOrEmpty(targetName)) {
                                    targetName = objectReferenceValue.name;
                                }
                            } else {
                                UnityEngine.Object newTarget = i == 0 ? AutoPopulateTargetReference(targetType, tweenType, el) : null;
                                el.SetObjectReferenceChecked(newTarget);
                            }
                        }

                        if (canHaveMultipleTargets) {
                            if (draw) {
                                Rect buttonRect = new Rect(pos.x + pos.width - 22f, pos.y, 20f, EditorGUIUtility.singleLineHeight);
                                if (i == 0) {
                                    if (GUI.Button(buttonRect, "+", EditorStyles.miniButton)) {
                                        arrayProp.InsertArrayElementAtIndex(arrayProp.arraySize - 1);
                                        return height; // early-exit because Unity 2019 throws an exception while multi-editing
                                    }
                                } else {
                                    if (GUI.Button(buttonRect, "-", EditorStyles.miniButton)) {
                                        arrayProp.DeleteArrayElementAtIndex(i);
                                        return height;
                                    }
                                }
                            }
                        } else if (!draw) {
                            if (tweenType == TweenType.TweenAnimationComponent && objectReferenceValue is TweenAnimationComponent animationComponent && animationComponent.animation is TweenAnimation tweenAnimation) {
                                List<PrimeTweenManager.CurrentAnimationData> nullData = null;
                                duration = TweenAnimationPropDrawer.ProcessAnimationDataAndReturnTotalDuration(tweenAnimation, ref nullData);
                            }
                        }
                        MoveToNextLine();
                    }
                } else if (!prop.SetArraySizeChecked(0)) {
                    return height;
                }
            }

            // p2 todo it would be nice to select material property from the dropdown with the help of GetPropertyNames()
            Next(nameof(Data.stringParam));
            string stringParam = null;
            if (Utils.IsMaterialPropertyAnimation(tweenType)) {
                Color origColor = GUI.backgroundColor;
                stringParam = prop.stringValue;
                if (targetMaterialOrRenderer != null && !Utils.IsValidMaterialProperty(tweenType, targetMaterialOrRenderer, Shader.PropertyToID(stringParam))) {
                    GUI.backgroundColor = invalidInputColor;
                }
                PropertyField(_materialPropertyNameGuiContent);
                GUI.backgroundColor = origColor;
            }

            Next(nameof(Data._customData));
            bool enableShakeFalloff = false;
            _eventNamesSb.Clear(); // clear unconditionally to not mix different props with each other
            if (Data.IsCustomTweenType(tweenType)
                || tweenType == TweenType.ShakeCustom
                || tweenType == TweenType.Callback
                ) {
                if (!prop.SetArraySizeChecked(1)) {
                    return height;
                }
                prop.NextVisible("size", true);
                prop.NextVisible("data");

                Next(nameof(Data.Custom.callback), true);
                DrawUnityEvent(tweenType == TweenType.Callback, null, nameof(Data.Custom.unityEventFloat));
                DrawUnityEvent(tweenType == TweenType.CustomFloat, _onValueChangeGuiContent, nameof(Data.Custom.unityEventColor));
                DrawUnityEvent(tweenType == TweenType.CustomColor, _onValueChangeGuiContent, nameof(Data.Custom.unityEventVector2));
                DrawUnityEvent(tweenType == TweenType.CustomVector2, _onValueChangeGuiContent, nameof(Data.Custom.unityEventVector3));
                DrawUnityEvent(tweenType == TweenType.CustomVector3 || tweenType == TweenType.ShakeCustom, _onValueChangeGuiContent, nameof(Data.Custom.unityEventVector4));
                DrawUnityEvent(tweenType == TweenType.CustomVector4, _onValueChangeGuiContent, nameof(Data.Custom.unityEventRect));
                DrawUnityEvent(tweenType == TweenType.CustomRect, _onValueChangeGuiContent, nameof(Data.boolParam));
                void DrawUnityEvent(bool check, GUIContent guiContent, string nextPropName) {
                    if (check) {
                        PropertyField(guiContent, true);
                        prop.Next(/*"m_PersistentCalls",*/ true); // expectedName should be commented out because it was renamed in the past
                        prop.Next(/*"m_Calls",*/ true);
                        Assert.IsTrue(prop.isArray);
                        int arraySize = prop.arraySize;
                        if (arraySize == 0) {
                            prop.ExitCurrentDepth();
                        } else {
                            prop.Next("Array", true);
                            prop.Next("size", true);
                            prop.Next("data", true);
                            for (int i = 0; i < arraySize; i++) {
                                // Debug.Log(prop.propertyPath);
                                prop.Next(/*"m_Target", */true);
                                UnityEngine.Object eventTarget = prop.objectReferenceValue;
                                prop.Next(/*"m_TargetAssemblyTypeName", */false); // added in Unity 2020.1 https://github.com/Unity-Technologies/UnityCsReference/commit/2dce98888bf4f3b50cdb55b3ee761414b15bf7dc#diff-894c7d72950515231708ebe40ee39b7bc032a2d7b26af8fd0af7927dc2af7ef0
                                string methodName = prop.stringValue;
                                prop.Next(/*"m_MethodName", */false);
                                if (prop.propertyType == SerializedPropertyType.String) {
                                    methodName = prop.stringValue;
                                }
                                if (eventTarget != null && !string.IsNullOrEmpty(methodName)) {
                                    if (_eventNamesSb.Length > 0) {
                                        _eventNamesSb.Append(", ");
                                    }
                                    _eventNamesSb
                                        .Append(eventTarget.GetType().Name)
                                        .Append('.')
                                        .Append(methodName);
                                }
                                prop.ExitCurrentDepth();
                            }
                        }
                        prop.CheckName(nextPropName);
                    } else {
                        prop.Next(nextPropName);
                    }
                }
            } else {
                if (!prop.SetArraySizeChecked(0)) {
                    return height;
                }
                Next(nameof(Data.boolParam));
            }

            if (tweenType == TweenType.Callback) {
                if (didTweenTypeChange) {
                    prop.SetBoolChecked(true);
                }
                PropertyField(_warnIfTargetDestroyedGuiContent);

                Next(nameof(Data.callbackDirectionMode));
                if (didTweenTypeChange) {
                    prop.SetIntChecked((int)TweenAnimation.CallbackDirection.BothDirections);
                }
                PropertyField();

                Next(nameof(Data.startValue));
                Next(nameof(Data.endValue));
            } else if (isShake) {
                if (tweenType != TweenType.ShakeCamera) {
                    if (didTweenTypeChange) {
                        prop.SetBoolChecked(false);
                    }
                    PropertyField(_shakeEnableFalloffGuiContent);
                    enableShakeFalloff = prop.boolValue;
                }

                Next(nameof(Data.callbackDirectionMode));
                Next(nameof(Data.startValue));
                Next(nameof(TweenAnimation.ValueWrapper.x), true);
                if (tweenType == TweenType.ShakeCustom) {
                    if (draw) {
                        EditorGUI.MultiPropertyField(pos, _xyzLabels, prop, _startValueGuiContent);
                    } else {
                        Next(nameof(TweenAnimation.ValueWrapper.y));
                        Next(nameof(TweenAnimation.ValueWrapper.z));
                        Next(nameof(TweenAnimation.ValueWrapper.w));
                    }
                    AddHeight(EditorGUI.GetPropertyHeight(SerializedPropertyType.Vector3, _startValueGuiContent));
                } else {
                    Next(nameof(TweenAnimation.ValueWrapper.y));
                    Next(nameof(TweenAnimation.ValueWrapper.z));
                    Next(nameof(TweenAnimation.ValueWrapper.w));
                }

                PropertyField(_shakeFrequencyGuiContent);
                if (draw) ShakeSettingsPropDrawer.ClampFrequency(prop);

                Next(nameof(Data.endValue));
                Next(nameof(TweenAnimation.ValueWrapper.x), true);
                if (tweenType == TweenType.ShakeCamera) {
                    if (didTweenTypeChange) {
                        prop.SetFloatChecked(0.5f);
                    }
                    PropertyField(_strengthFactorGuiContent);
                    if (draw) TweenSettingsPropDrawer.ClampProperty(prop, 0.5f);
                    Next(nameof(TweenAnimation.ValueWrapper.y));
                    Next(nameof(TweenAnimation.ValueWrapper.z));
                    Next(nameof(TweenAnimation.ValueWrapper.w));
                } else if (isShake) {
                    if (draw) {
                        if (didTweenTypeChange && !prop.hasMultipleDifferentValues) {
                            var copy = prop.Copy();
                            prop.floatValue = 0.5f;
                            prop.Next(nameof(TweenAnimation.ValueWrapper.y));
                            prop.floatValue = 0.5f;
                            prop.Next(nameof(TweenAnimation.ValueWrapper.z));
                            prop.floatValue = 0.5f;
                            prop = copy;
                        }
                        EditorGUI.MultiPropertyField(pos, _xyzLabels, prop, _shakeStrengthGuiContent);
                    } else {
                        Next(nameof(TweenAnimation.ValueWrapper.y));
                        Next(nameof(TweenAnimation.ValueWrapper.z));
                        Next(nameof(TweenAnimation.ValueWrapper.w));
                    }
                    AddHeight(EditorGUI.GetPropertyHeight(SerializedPropertyType.Vector3, _shakeStrengthGuiContent));

                    if (draw) EditorGUI.Slider(pos, prop, 0f, 1f, _shakeAsymmetryGuiContent);
                    MoveToNextLine();
                }
            } else if (
                tweenType == TweenType.Disabled
                || tweenType == TweenType.TweenAnimationComponent
                || tweenType == TweenType.Delay
                ) {
                prop.CheckName(nameof(Data.boolParam));
                if (tweenType == TweenType.TweenAnimationComponent) {
                    if (didTweenTypeChange) {
                        prop.SetBoolChecked(false);
                    }
                    PropertyField(_isReversedGuiContent);

                    if (prop.boolValue && _filteredTargetsCache.FirstOrDefault() is TweenAnimationComponent nested && nested.animation is TweenAnimation animation && !animation.isReversible) {
                        const float h = 30f; // using `EditorStyles.helpBox.CalcHeight(guiContent, pos.width);` doesn't work because `pos.width` fluctuates between Layout and Repaint
                        pos.height = h;
                        if (draw) {
                            EditorGUI.HelpBox(pos, Constants.nestedAnimationShouldBeReversible, MessageType.Error);
                        }
                        AddHeight(h + EditorGUIUtility.standardVerticalSpacing);
                    }
                }

                Next(nameof(Data.callbackDirectionMode));
                Next(nameof(Data.startValue));
                Next(nameof(Data.endValue));
            } else {
                if (draw) {
                    // p1 todo add a feature to pick the current value into start or end values. Instead of entering values manually, the user can press "pick current" button
                    float prevPosY = pos.y;
                    bool isCustom = Data.IsCustomTweenType(tweenType);
                    bool drawStartFromCurrentToggle = !isCustom;
                    if (PrimeTweenManager._playModeState == PlayModeStateChange.EnteredPlayMode) {
                        // Populate startValue automatically only in Edit Mode. But at runtime, always use the saved value from Edit Mode.
                        prop.SetBoolChecked(true);
                    }
                    var idAndEndValue = ValueContainerStartEndPropDrawer.Draw(ref pos, prop, tweenType, drawStartFromCurrentToggle, false, _startValueGuiContent, _endValueGuiContent, TweenAnimation._endValueHighlightData.id, true);
                    if (!TweenAnimation.isPreviewing
                        && Event.current.type == EventType.Repaint
                        && !isCustom
                        && PrimeTweenManager.EnteredEditMode
                        && currentAnimation != null
                       ) {
                        var manager = PrimeTweenManager.Instance;
                        if (idAndEndValue.HasValue) {
                            (int id, TweenAnimation.ValueWrapper endValue) = idAndEndValue.Value;
                            Assert.AreNotEqual(0, id);
                            if (TweenAnimation._endValueHighlightData.id != id) {
                                manager.ResetCurrentTweenAnimations();
                                manager.TryAddCurrentTweenAnimation(currentAnimation);

                                Data? iniData = null;
                                foreach (var target in _filteredTargetsCache) {
                                    var iniVal = TweenAnimation.GetCurrentValue(operation, target, tweenType, stringParam);
                                    if (iniVal.HasValue) {
                                        iniData = new Data {
                                            tweenType = tweenType,
                                            targets = _filteredTargetsCache.ToList(),
                                            stringParam = stringParam,
                                            startValue = iniVal.Value,
                                            endValue = endValue,
                                            duration = 1f
                                        };
                                        break;
                                    }
                                }

                                string path = prop.propertyPath;
                                int lastIndex = path.LastIndexOf(".endValue.w", StringComparison.Ordinal);
                                TweenAnimation._endValueHighlightData = (id, GUIUtility.keyboardControl, currentAnimation, path.Substring(0, lastIndex), iniData);
                                // Debug.Log($"set _endValueHighlightData id:{id}, keyboardControl:{GUIUtility.keyboardControl}, {TweenAnimation._endValueHighlightData.propertyPath}");
                            }

                            for (int i = 0; i < _filteredTargetsCache.Count; i++) {
                                var data = new Data {
                                    tweenType = tweenType,
                                    targets = _filteredTargetsCache,
                                    stringParam = stringParam,
                                    endValue = endValue,
                                    duration = 1f
                                };
                                var tween = data.StartTweenOrLogError(currentAnimation, i);
                                if (tween.isAlive) {
                                    tween.Complete();
                                }
                            }
                        } else if (currentAnimation == TweenAnimation._endValueHighlightData.animation && TweenAnimation._endValueHighlightData.keyboardControl != GUIUtility.keyboardControl) {
                            manager.ResetCurrentTweenAnimations();
                        }
                    }

                    height += pos.y - prevPosY;
                } else {
                    AddHeight(ValueContainerStartEndPropDrawer.GetHeight(prop, null, tweenType));
                    Next(nameof(Data.callbackDirectionMode));
                    Next(nameof(Data.startValue));
                    Next(nameof(Data.endValue));
                }
            }

            Next(nameof(Data.duration));
            if (tweenType == TweenType.Disabled ||
                tweenType == TweenType.TweenAnimationComponent ||
                tweenType == TweenType.Callback) {
            } else {
                pos.height = EditorGUIUtility.singleLineHeight;
                if (draw) TweenSettingsPropDrawer.DrawDuration(pos, prop);
                duration = prop.floatValue;
                MoveToNextLine();
            }

            int cycles = -2;
            if (!Utils.CanHaveCycles(tweenType)) {
                Next(nameof(Data.ease));
                Next(nameof(Data.customEase));
                Next(nameof(Data.cycles));
                Next(nameof(Data.cycleMode));
            } else {
                if (isShake) {
                    Next(nameof(Data.ease));
                    if (enableShakeFalloff) {
                        PropertyField(_shakeFalloffEaseGuiContent);
                        if (prop.intValue == (int)Ease.Custom && prop.SetIntChecked((int)Ease.Default)) {
                            Debug.LogWarning($"Ease.Custom is not supported for {nameof(ShakeSettings.falloffEase)}.");
                        }
                    }
                } else {
                    float prevPosY = pos.y;
                    TweenSettingsPropDrawer.DrawEaseAndCycles(out cycles, prop, ref pos, false, draw, _cyclesGuiContent);
                    height += pos.y - prevPosY;
                }
            }

            // Debug.Log($"1 {draw} {arrayIndex}");
            if (arrayIndex != -1) {
                if (header.operation != operation
                    || header.tweenType != tweenType
                    || header.targetName != targetName
                    || header.insertionTime != insertionTime
                    || header.duration != duration
                    || header.cycles != cycles
                    || !StringBuilderEquals(_eventNamesSb, header.eventNames)
                   ) {
                    _sb.Clear();
                    _sb.Append(operation);
                    if (isInsert) {
                        _sb.Append(" at ").AppendFormat("{0:0.0#}s", insertionTime);
                    }

                    const string separator = "   /   ";
                    _sb.Append(separator);
                    _sb.Append(tweenType);
                    if (_eventNamesSb.Length > 0) {
                        _sb.Append(separator)
                            .Append(_eventNamesSb);
                    } else if (!string.IsNullOrEmpty(targetName)) {
                        _sb.Append(separator).Append(targetName);
                    }
                    if (duration != -1f) {
                        _sb.Append(separator).AppendFormat("{0:0.0#}s", duration);
                        if (cycles > 1) {
                            _sb.Append(" (x").Append(cycles).Append(')');
                        }
                    }

                    header.operation = operation;
                    header.tweenType = tweenType;
                    header.targetName = targetName;
                    header.insertionTime = insertionTime;
                    header.duration = duration;
                    header.cycles = cycles;
                    header.eventNames = _eventNamesSb.ToString();

                    if (header.guiContent == null) {
                        header.guiContent = new GUIContent();
                    }
                    header.guiContent.text = _sb.ToString();
                    if (currentAnimation != null) {
                        // Debug.Log($"header.guiContent {prop.propertyPath} currentAnimation {currentAnimation.GetHashCode()} {header.guiContent.text}");
                        currentAnimation._headers[arrayIndex] = header;
                    }
                }
            }

            bool StringBuilderEquals(StringBuilder sb, string str) {
                if (sb.Length != str.Length) {
                    return false;
                }
                for (int i = 0; i < sb.Length; i++) {
                    if (sb[i] != str[i]) {
                        return false;
                    }
                }
                return true;
            }

            return foldedHeight ?? height;
        }

        void PropertyField(GUIContent guiContent = null, bool isMultiLine = false) {
            float propertyHeight = isMultiLine ? EditorGUI.GetPropertyHeight(prop, false) : EditorGUIUtility.singleLineHeight;
            pos.height = propertyHeight;
            if (draw) EditorGUI.PropertyField(pos, prop, guiContent, false);
            AddHeight(propertyHeight + EditorGUIUtility.standardVerticalSpacing);
        }
        void Next(string expectedName, bool enterChildren = false) => prop.Next(expectedName, enterChildren);
        void MoveToNextLine() => AddHeight(EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);
        void AddHeight(float h) {
            pos.y += h;
            height += h;
        }
    }

    static UnityEngine.Object AutoPopulateTargetReference(Type type, TweenType tweenType, SerializedProperty prop) {
        // p1 todo this has a bug that confuses references. To reproduce: create object1 that references child1. Copy object1, select both copies and change their tweenType. Their target references will be swapped
        /*if (prop.serializedObject.isEditingMultipleObjects) {
            return null;
        }
        if (tweenType == TweenType.TweenAnimationComponent) {
            return null;
        }
        if (typeof(Component).IsAssignableFrom(type)
            #if UNITY_2021_2_OR_NEWER
            && UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() == null
            #else
            && UnityEditor.Experimental.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() == null
            #endif
            && TweenAnimationPropDrawer._currentAnimation.context is MonoBehaviour mb && mb
           ) {
            return mb.GetComponentInChildren(type);
            // return mb.GetComponentInChildren(type) ??
            // #if UNITY_2021_2_OR_NEWER
            // UnityEngine.Object.FindAnyObjectByType(type);
            // #else
            // UnityEngine.Object.FindObjectOfType(type);
            // #endif
        }*/
        return null;
    }

    static int GetArrayIndex(string propertyPath) {
        int startIndex = propertyPath.LastIndexOf('[');
        if (startIndex == -1) {
            return -1;
        }
        Assert.IsTrue(startIndex >= 0);

        int endIndex = propertyPath.IndexOf(']', startIndex);
        Assert.IsTrue(endIndex > 0);

        int result = 0;
        for (int i = startIndex + 1; i < endIndex; i++)
        {
            char c = propertyPath[i];
            Assert.IsTrue(c >= '0' && c <= '9');
            result = result * 10 + (c - '0');
        }

        return result;
    }
}
#endif // PRIME_TWEEN_PRO
