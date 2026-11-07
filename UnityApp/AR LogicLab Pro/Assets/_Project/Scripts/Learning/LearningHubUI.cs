using System;
using System.Collections;
using ARLogicLab.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARLogicLab.Learning
{
    [DisallowMultipleComponent]
    public sealed class LearningHubUI : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color(0.025f, 0.055f, 0.10f, 1.0f);
        private static readonly Color PanelColor = new Color(0.055f, 0.11f, 0.18f, 0.96f);
        private static readonly Color AccentColor = new Color(0.05f, 0.66f, 0.82f, 1.0f);

        private GameObject homeView;
        private GameObject lessonView;
        private GameObject practiceView;
        private Text lessonTitleText;
        private Text lessonObjectiveText;
        private Text lessonStepTitleText;
        private Text lessonBodyText;
        private Text lessonPageText;
        private Button lessonPreviousButton;
        private Button lessonNextButton;
        private Text lessonNextLabel;
        private Button practiceGatePreviousButton;
        private Button practiceGateNextButton;
        private Text practiceGateNameText;
        private Button practiceInputAButton;
        private Button practiceInputBButton;
        private Text practiceInputALabel;
        private Text practiceInputBLabel;
        private Text practicePromptText;
        private Text practiceResultText;
        private CanvasGroup lessonCardCanvasGroup;
        private Button lessonNarrationButton;
        private Text lessonNarrationButtonLabel;
        private AudioSource narrationAudioSource;
        private Coroutine viewTransitionRoutine;
        private Coroutine lessonCardRoutine;
        private Coroutine narrationRoutine;
        private LearningModuleInfo currentModule;
        private int currentPage;
        private int currentGateIndex;
        private bool inputA;
        private bool inputB;

        private void Start()
        {
            EnsureInputSystemEventSystem();
            EnsureNarrationAudioSource();
            BuildCanvas();
            ShowHome();
        }

        private void EnsureNarrationAudioSource()
        {
            narrationAudioSource = GetComponent<AudioSource>();
            if (narrationAudioSource == null)
                narrationAudioSource = gameObject.AddComponent<AudioSource>();

            narrationAudioSource.playOnAwake = false;
            narrationAudioSource.loop = false;
            narrationAudioSource.spatialBlend = 0.0f;
            narrationAudioSource.volume = 0.9f;
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("Learning Hub Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080.0f, 1920.0f);
            scaler.matchWidthOrHeight = 0.5f;

            homeView = CreateFullScreenView("Learning Home", canvasObject.transform);
            lessonView = CreateFullScreenView("Learning Lesson", canvasObject.transform);
            practiceView = CreateFullScreenView("Learning Practice", canvasObject.transform);
            BuildHomeView();
            BuildLessonView();
            BuildPracticeView();
        }

        private GameObject CreateFullScreenView(string name, Transform parent)
        {
            GameObject view = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            view.transform.SetParent(parent, false);
            RectTransform rect = view.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            view.GetComponent<Image>().color = BackgroundColor;
            return view;
        }

        private void BuildHomeView()
        {
            CreateText("Learning Hub Title", homeView.transform, "AR LogicLab Pro | Learn Logic", 58, FontStyle.Bold,
                new Vector2(0.0f, 805.0f), new Vector2(1000.0f, 100.0f), TextAnchor.MiddleCenter);
            CreateText("Learning Hub Subtitle", homeView.transform, "Choose a module, read the lesson, then try the live input explorer.", 28, FontStyle.Normal,
                new Vector2(0.0f, 710.0f), new Vector2(960.0f, 90.0f), TextAnchor.MiddleCenter);
            CreateAccentRule(homeView.transform, new Vector2(0.0f, 755.0f), 260.0f);

            LearningModuleInfo[] modules = LearningModuleCatalog.GetAll();
            for (int i = 0; i < modules.Length; i++)
            {
                int capturedIndex = i;
                LearningModuleInfo module = modules[i];
                string label = module.Title + "\n" + module.Subtitle;
                Button moduleButton = CreateButton("Module " + (i + 1), homeView.transform, label, 27,
                    new Vector2(0.0f, 410.0f - i * 205.0f), new Vector2(970.0f, 170.0f),
                    delegate { OpenModule(modules[capturedIndex]); }, GetModuleColor(i));
                CreateAccentMarker(moduleButton.transform);
            }

            CreateButton("Open Quiz", homeView.transform, "Take Logic Quiz", 26,
                new Vector2(-220.0f, -600.0f), new Vector2(360.0f, 82.0f), OpenQuiz, new Color(0.08f, 0.32f, 0.43f, 1.0f));
            CreateButton("Open Progress", homeView.transform, "View Progress", 26,
                new Vector2(220.0f, -600.0f), new Vector2(360.0f, 82.0f), OpenProgress, new Color(0.08f, 0.32f, 0.43f, 1.0f));
            CreateButton("Open AR Lab", homeView.transform, "Open AR Circuit Lab", 32,
                new Vector2(0.0f, -735.0f), new Vector2(620.0f, 100.0f), OpenArLab, AccentColor);
            CreateText("Learning Hub Footer", homeView.transform, "Five guided topics | Interactive practice is not graded", 22, FontStyle.Normal,
                new Vector2(0.0f, -855.0f), new Vector2(900.0f, 55.0f), TextAnchor.MiddleCenter);
        }

        private void BuildLessonView()
        {
            CreateButton("Back to Modules", lessonView.transform, "Modules", 24,
                new Vector2(-390.0f, 825.0f), new Vector2(230.0f, 72.0f), ShowHome, PanelColor);
            lessonTitleText = CreateText("Lesson Module Title", lessonView.transform, "", 48, FontStyle.Bold,
                new Vector2(70.0f, 825.0f), new Vector2(730.0f, 90.0f), TextAnchor.MiddleCenter);
            lessonObjectiveText = CreateText("Lesson Objective", lessonView.transform, "", 28, FontStyle.Normal,
                new Vector2(0.0f, 675.0f), new Vector2(930.0f, 125.0f), TextAnchor.MiddleCenter);
            lessonStepTitleText = CreateText("Lesson Step Title", lessonView.transform, "", 38, FontStyle.Bold,
                new Vector2(0.0f, 475.0f), new Vector2(950.0f, 90.0f), TextAnchor.MiddleCenter);

            GameObject lessonCard = CreatePanel("Lesson Text Card", lessonView.transform, new Vector2(0.0f, 105.0f), new Vector2(960.0f, 500.0f), PanelColor);
            lessonCardCanvasGroup = lessonCard.AddComponent<CanvasGroup>();
            CreateAccentRule(lessonCard.transform, new Vector2(0.0f, 232.0f), 300.0f);
            lessonBodyText = CreateText("Lesson Explanation", lessonCard.transform, "", 32, FontStyle.Normal,
                Vector2.zero, new Vector2(870.0f, 420.0f), TextAnchor.MiddleLeft);
            lessonPageText = CreateText("Lesson Page", lessonView.transform, "", 24, FontStyle.Normal,
                new Vector2(0.0f, -190.0f), new Vector2(500.0f, 60.0f), TextAnchor.MiddleCenter);

            lessonNarrationButton = CreateButton("Play Lesson Narration", lessonView.transform, "Play narration", 24,
                new Vector2(0.0f, -265.0f), new Vector2(380.0f, 64.0f), PlayOrStopNarration, new Color(0.08f, 0.32f, 0.43f, 1.0f));
            lessonNarrationButtonLabel = lessonNarrationButton.GetComponentInChildren<Text>();

            lessonPreviousButton = CreateButton("Previous Lesson Page", lessonView.transform, "Previous", 28,
                new Vector2(-245.0f, -365.0f), new Vector2(300.0f, 82.0f), PreviousLessonPage, PanelColor);
            lessonNextButton = CreateButton("Next Lesson Page", lessonView.transform, "Next", 28,
                new Vector2(245.0f, -365.0f), new Vector2(300.0f, 82.0f), NextLessonPage, AccentColor);
            lessonNextLabel = lessonNextButton.GetComponentInChildren<Text>();
            CreateButton("Open Module Practice", lessonView.transform, "Try the interactive explorer", 30,
                new Vector2(0.0f, -500.0f), new Vector2(700.0f, 90.0f), ShowPractice, new Color(0.08f, 0.38f, 0.52f, 1.0f));
            CreateText("Lesson Guidance", lessonView.transform, "Use Previous and Next to read every lesson page.", 22, FontStyle.Normal,
                new Vector2(0.0f, -620.0f), new Vector2(900.0f, 60.0f), TextAnchor.MiddleCenter);
        }

        private void BuildPracticeView()
        {
            CreateButton("Practice Back to Lesson", practiceView.transform, "Lesson", 24,
                new Vector2(-390.0f, 825.0f), new Vector2(230.0f, 72.0f), ShowLesson, PanelColor);
            CreateText("Practice Heading", practiceView.transform, "Try It", 54, FontStyle.Bold,
                new Vector2(60.0f, 825.0f), new Vector2(600.0f, 90.0f), TextAnchor.MiddleCenter);
            practicePromptText = CreateText("Practice Prompt", practiceView.transform, "", 30, FontStyle.Normal,
                new Vector2(0.0f, 650.0f), new Vector2(930.0f, 150.0f), TextAnchor.MiddleCenter);

            practiceGatePreviousButton = CreateButton("Previous Practice Gate", practiceView.transform, "<", 40,
                new Vector2(-310.0f, 465.0f), new Vector2(130.0f, 82.0f), PreviousPracticeGate, PanelColor);
            practiceGateNameText = CreateText("Practice Gate Name", practiceView.transform, "", 36, FontStyle.Bold,
                new Vector2(0.0f, 465.0f), new Vector2(500.0f, 82.0f), TextAnchor.MiddleCenter);
            practiceGateNextButton = CreateButton("Next Practice Gate", practiceView.transform, ">", 40,
                new Vector2(310.0f, 465.0f), new Vector2(130.0f, 82.0f), NextPracticeGate, PanelColor);

            practiceInputAButton = CreateButton("Toggle Input A", practiceView.transform, "Input A: 0", 34,
                new Vector2(-250.0f, 270.0f), new Vector2(360.0f, 110.0f), ToggleInputA, new Color(0.08f, 0.37f, 0.56f, 1.0f));
            practiceInputBButton = CreateButton("Toggle Input B", practiceView.transform, "Input B: 0", 34,
                new Vector2(250.0f, 270.0f), new Vector2(360.0f, 110.0f), ToggleInputB, new Color(0.08f, 0.37f, 0.56f, 1.0f));
            practiceInputALabel = practiceInputAButton.GetComponentInChildren<Text>();
            practiceInputBLabel = practiceInputBButton.GetComponentInChildren<Text>();

            GameObject resultCard = CreatePanel("Practice Result Card", practiceView.transform, new Vector2(0.0f, -120.0f), new Vector2(930.0f, 300.0f), PanelColor);
            CreateAccentRule(resultCard.transform, new Vector2(0.0f, 132.0f), 220.0f);
            practiceResultText = CreateText("Practice Result", resultCard.transform, "", 34, FontStyle.Bold,
                Vector2.zero, new Vector2(850.0f, 235.0f), TextAnchor.MiddleCenter);
            CreateButton("Practice Modules", practiceView.transform, "Back to Modules", 26,
                new Vector2(-245.0f, -545.0f), new Vector2(360.0f, 82.0f), ShowHome, PanelColor);
            CreateButton("Practice Open AR", practiceView.transform, "Open AR Lab", 26,
                new Vector2(245.0f, -545.0f), new Vector2(360.0f, 82.0f), OpenArLab, AccentColor);
            CreateText("Practice Hint", practiceView.transform, "Tap an input to switch it between 0 and 1.", 22, FontStyle.Normal,
                new Vector2(0.0f, -680.0f), new Vector2(900.0f, 58.0f), TextAnchor.MiddleCenter);
        }

        private void OpenModule(LearningModuleInfo module)
        {
            currentModule = module;
            currentPage = 0;
            currentGateIndex = 0;
            inputA = false;
            inputB = false;
            RefreshLesson();
            SetActiveView(lessonView);
        }

        private void RefreshLesson()
        {
            if (currentModule == null) return;
            StopNarration();
            lessonTitleText.text = currentModule.Title;
            lessonObjectiveText.text = "Learning goal: " + currentModule.Objective;
            lessonStepTitleText.text = "" + (currentPage + 1) + ". " + currentModule.PageTitles[currentPage];
            lessonBodyText.text = currentModule.PageBodies[currentPage];
            lessonPageText.text = "Page " + (currentPage + 1) + " of " + currentModule.PageTitles.Length;
            lessonPreviousButton.interactable = currentPage > 0;
            lessonNextLabel.text = currentPage == currentModule.PageTitles.Length - 1 ? "Open Practice" : "Next";
            if (lessonCardRoutine != null) StopCoroutine(lessonCardRoutine);
            lessonCardRoutine = StartCoroutine(FadeLessonCardIn());
        }

        private void PreviousLessonPage()
        {
            if (currentModule == null || currentPage <= 0) return;
            currentPage--;
            RefreshLesson();
        }

        private void NextLessonPage()
        {
            if (currentModule == null) return;
            if (currentPage < currentModule.PageTitles.Length - 1)
            {
                currentPage++;
                RefreshLesson();
            }
            else ShowPractice();
        }

        private void ShowLesson()
        {
            if (currentModule == null) { ShowHome(); return; }
            RefreshLesson();
            SetActiveView(lessonView);
        }

        private void ShowPractice()
        {
            if (currentModule == null) { ShowHome(); return; }
            practicePromptText.text = currentModule.PracticePrompt;
            bool hasGateChoices = currentModule.PracticeGates != null && currentModule.PracticeGates.Length > 0;
            practiceGatePreviousButton.gameObject.SetActive(hasGateChoices);
            practiceGateNameText.gameObject.SetActive(hasGateChoices);
            practiceGateNextButton.gameObject.SetActive(hasGateChoices);
            UpdatePractice();
            SetActiveView(practiceView);
        }

        private void PreviousPracticeGate()
        {
            if (currentModule == null || currentModule.PracticeGates.Length < 2) return;
            currentGateIndex = (currentGateIndex + currentModule.PracticeGates.Length - 1) % currentModule.PracticeGates.Length;
            UpdatePractice();
        }

        private void NextPracticeGate()
        {
            if (currentModule == null || currentModule.PracticeGates.Length < 2) return;
            currentGateIndex = (currentGateIndex + 1) % currentModule.PracticeGates.Length;
            UpdatePractice();
        }

        private void ToggleInputA() { inputA = !inputA; UpdatePractice(); }
        private void ToggleInputB() { inputB = !inputB; UpdatePractice(); }

        private void UpdatePractice()
        {
            if (currentModule == null || practiceResultText == null) return;
            practiceInputALabel.text = "Input A: " + (inputA ? "1" : "0");
            practiceInputBLabel.text = "Input B: " + (inputB ? "1" : "0");
            bool hasGateChoices = currentModule.PracticeGates != null && currentModule.PracticeGates.Length > 0;
            if (hasGateChoices) practiceGateNameText.text = currentModule.PracticeGates[currentGateIndex].ToString();

            LearningPracticeResult result = LearningModuleEvaluator.Evaluate(currentModule, currentGateIndex, inputA, inputB);
            string output = result.PrimaryLabel + ": " + result.PrimaryValue;
            if (!String.IsNullOrEmpty(result.SecondaryLabel))
                output += "\n" + result.SecondaryLabel + ": " + result.SecondaryValue;
            output += "\n\n" + result.Explanation;
            practiceResultText.text = output;
        }

        private void ShowHome()
        {
            SetActiveView(homeView);
        }

        private void SetActiveView(GameObject active)
        {
            if (active != lessonView) StopNarration();
            if (viewTransitionRoutine != null) StopCoroutine(viewTransitionRoutine);

            GameObject[] views = { homeView, lessonView, practiceView };
            for (int i = 0; i < views.Length; i++)
            {
                CanvasGroup group = views[i].GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                if (views[i] != active)
                {
                    group.alpha = 0.0f;
                    views[i].SetActive(false);
                }
            }

            CanvasGroup activeGroup = active.GetComponent<CanvasGroup>();
            active.SetActive(true);
            activeGroup.alpha = 0.0f;
            activeGroup.interactable = true;
            activeGroup.blocksRaycasts = true;
            viewTransitionRoutine = StartCoroutine(FadeViewIn(active, activeGroup));
        }

        private System.Collections.IEnumerator FadeViewIn(GameObject view, CanvasGroup group)
        {
            RectTransform rect = view.GetComponent<RectTransform>();
            Vector2 targetPosition = Vector2.zero;
            rect.anchoredPosition = new Vector2(0.0f, -18.0f);
            const float duration = 0.22f;
            float elapsed = 0.0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1.0f - Mathf.Pow(1.0f - t, 3.0f);
                group.alpha = eased;
                rect.anchoredPosition = Vector2.Lerp(new Vector2(0.0f, -18.0f), targetPosition, eased);
                yield return null;
            }

            group.alpha = 1.0f;
            rect.anchoredPosition = targetPosition;
            viewTransitionRoutine = null;
        }

        private System.Collections.IEnumerator FadeLessonCardIn()
        {
            if (lessonCardCanvasGroup == null) yield break;
            lessonCardCanvasGroup.alpha = 0.0f;
            const float duration = 0.18f;
            float elapsed = 0.0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                lessonCardCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            lessonCardCanvasGroup.alpha = 1.0f;
            lessonCardRoutine = null;
        }

        private void PlayOrStopNarration()
        {
            if (narrationAudioSource == null || currentModule == null) return;
            if (narrationAudioSource.isPlaying)
            {
                StopNarration();
                return;
            }

            string clipName = currentModule.Id + "_" + (currentPage + 1).ToString("00");
            AudioClip clip = Resources.Load<AudioClip>("Narration/" + clipName);
            if (clip == null)
            {
                Debug.LogError("Narration clip is missing: Resources/Narration/" + clipName);
                lessonNarrationButtonLabel.text = "Audio unavailable";
                return;
            }

            narrationAudioSource.clip = clip;
            narrationAudioSource.Play();
            lessonNarrationButtonLabel.text = "Stop narration";
            if (narrationRoutine != null) StopCoroutine(narrationRoutine);
            narrationRoutine = StartCoroutine(ResetNarrationButtonAfterPlayback());
        }

        private System.Collections.IEnumerator ResetNarrationButtonAfterPlayback()
        {
            while (narrationAudioSource != null && narrationAudioSource.isPlaying)
                yield return null;
            if (lessonNarrationButtonLabel != null)
                lessonNarrationButtonLabel.text = "Play narration";
            narrationRoutine = null;
        }

        private void StopNarration()
        {
            if (narrationAudioSource != null && narrationAudioSource.isPlaying)
                narrationAudioSource.Stop();
            if (narrationRoutine != null)
            {
                StopCoroutine(narrationRoutine);
                narrationRoutine = null;
            }
            if (lessonNarrationButtonLabel != null)
                lessonNarrationButtonLabel.text = "Play narration";
        }

        private void OpenArLab()
        {
            SceneManager.LoadScene("03_ARLab");
        }

        private void OpenQuiz()
        {
            SceneManager.LoadScene("04_Quiz");
        }

        private void OpenProgress()
        {
            SceneManager.LoadScene("05_Progress");
        }

        private void EnsureInputSystemEventSystem()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
                eventSystem = new GameObject("Learning UI Event System", typeof(EventSystem)).GetComponent<EventSystem>();

            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null) Destroy(legacyModule);
            InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null) inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private Button CreateButton(string name, Transform parent, string label, int fontSize, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action, Color color)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            image.color = color;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddSoftShadow(buttonObject);
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            Text text = CreateText("Label", buttonObject.transform, label, fontSize, FontStyle.Bold,
                Vector2.zero, size - new Vector2(28.0f, 18.0f), TextAnchor.MiddleCenter);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12.0f, 8.0f);
            textRect.offsetMax = new Vector2(-12.0f, -8.0f);
            return button;
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            panel.GetComponent<Image>().color = color;
            AddSoftShadow(panel);
            return panel;
        }

        private Text CreateText(string name, Transform parent, string value, int fontSize, FontStyle style, Vector2 position, Vector2 size, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Text text = textObject.GetComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Math.Max(18, fontSize - 8);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private void CreateAccentRule(Transform parent, Vector2 position, float width)
        {
            GameObject rule = new GameObject("Cyan Accent", typeof(RectTransform), typeof(Image));
            rule.transform.SetParent(parent, false);
            RectTransform rect = rule.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, 5.0f);
            Image image = rule.GetComponent<Image>();
            image.color = AccentColor;
            image.raycastTarget = false;
        }

        private void CreateAccentMarker(Transform parent)
        {
            GameObject marker = new GameObject("Cyan Accent Marker", typeof(RectTransform), typeof(Image));
            marker.transform.SetParent(parent, false);
            RectTransform rect = marker.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.0f, 0.18f);
            rect.anchorMax = new Vector2(0.0f, 0.82f);
            rect.pivot = new Vector2(0.0f, 0.5f);
            rect.anchoredPosition = new Vector2(10.0f, 0.0f);
            rect.sizeDelta = new Vector2(7.0f, 0.0f);
            Image image = marker.GetComponent<Image>();
            image.color = AccentColor;
            image.raycastTarget = false;
        }

        private void AddSoftShadow(GameObject target)
        {
            Shadow shadow = target.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.0f, 0.0f, 0.0f, 0.28f);
            shadow.effectDistance = new Vector2(0.0f, -5.0f);
            shadow.useGraphicAlpha = true;
        }

        private Color GetModuleColor(int index)
        {
            switch (index % 5)
            {
                case 0: return new Color(0.07f, 0.24f, 0.34f, 1.0f);
                case 1: return new Color(0.08f, 0.29f, 0.40f, 1.0f);
                case 2: return new Color(0.10f, 0.31f, 0.43f, 1.0f);
                case 3: return new Color(0.09f, 0.27f, 0.39f, 1.0f);
                default: return new Color(0.12f, 0.25f, 0.42f, 1.0f);
            }
        }
    }
}