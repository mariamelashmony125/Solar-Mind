using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Solar_Mind_AI.Models;
using Solar_Mind_AI.Services;
using CommunityToolkit.Maui.Media;
using System.Globalization;

namespace Solar_Mind_AI;

public partial class CopilotPage : ContentPage
{
    private readonly FirebaseChatService _chatService =
     new FirebaseChatService();

    private readonly GeminiChatService _geminiService =
        new GeminiChatService();

    private readonly SolarMindStateService _stateService;
    private readonly SolarMindContextService _contextService;

    // =========================================================
    // CURRENT CHAT
    // =========================================================

    private string _currentChatId =
        Guid.NewGuid().ToString();

    // True once the user sends a message or opens a previous chat.
    private bool _hasStartedChat = false;

    private bool _isWaitingForResponse = false;


    // =========================================================
    // CONSTRUCTOR
    // =========================================================

    public CopilotPage(
     SolarMindStateService stateService,
     SolarMindContextService contextService)
    {
        InitializeComponent();

        _stateService = stateService;
        _contextService = contextService;

#if ANDROID
        // Remove Android underline from Editor
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping(
            "NoUnderline",
            (handler, view) =>
            {
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(
                        Android.Graphics.Color.Transparent);
            });
#endif

        // =========================
        // USER FIRST NAME
        // =========================

        string firstName =
            Preferences.Get("UserFirstName", "User");

        GreetingLabel.Text =
            $"Hello, {firstName}! 👋";


        // =========================
        // INPUT EVENTS
        // =========================

        MessageEntry.Focused += MessageEntry_Focused;
        MessageEntry.Unfocused += MessageEntry_Unfocused;
    }


    // =========================================================
    // BACK BUTTON
    // =========================================================
    private async void OnBackButtonClicked(
        object? sender,
        EventArgs e)
    {
        MessageEntry.Unfocus();

        await Shell.Current.Navigation.PopModalAsync();
    }


    // =========================================================
    // MORE BUTTON
    // =========================================================

    private async void OnMoreButtonClicked(
        object sender,
        TappedEventArgs e)
    {
        string action =
            await DisplayActionSheet(
                "Solar Copilot Options",
                "Cancel",
                null,
                "New Chat",
                "Previous Chats");

        if (action == "New Chat")
        {
            await StartNewChat();
        }
        else if (action == "Previous Chats")
        {
            await LoadChatHistoryFromFirebase();
        }
    }


    // =========================================================
    // NEW CHAT
    // =========================================================

    private async Task StartNewChat()
    {
        _hasStartedChat = false;

        _currentChatId =
            Guid.NewGuid().ToString();

        ChatMessagesContainer.Children.Clear();

        SuggestedQuestionsContainer.IsVisible = true;

        MessageEntry.Text = string.Empty;

        MessageEntry.Unfocus();

        await MainThread.InvokeOnMainThreadAsync(
            async () =>
            {
                await Task.Delay(100);

                try
                {
                    await ChatScrollView.ScrollToAsync(
                        0,
                        0,
                        false);
                }
                catch
                {
                }
            });

        await DisplayAlert(
            "New Chat",
            "Started a new conversation successfully.",
            "OK");
    }


    // =========================================================
    // SEND MESSAGE
    // =========================================================

    private async void OnSendButtonClicked(
        object sender,
        EventArgs e)
    {
        string userMessage =
            MessageEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userMessage))
            return;

        if (_isWaitingForResponse)
            return;

        _isWaitingForResponse = true;

        try
        {
            // =================================================
            // CHAT STARTED
            // =================================================

            _hasStartedChat = true;

            SuggestedQuestionsContainer.IsVisible = false;


            // =================================================
            // USER TIMESTAMP
            // =================================================

            string userTimestamp =
                DateTime.Now.ToString("h:mm tt");


            // =================================================
            // SHOW USER MESSAGE
            // =================================================

            AddUserMessageToUI(
                userMessage,
                userTimestamp);


            // =================================================
            // SAVE USER MESSAGE
            // =================================================

            await _chatService.SaveMessageAsync(
                _currentChatId,
                "User",
                userMessage);


            // =================================================
            // CLEAR INPUT
            // =================================================

            MessageEntry.Text = string.Empty;

            MessageEntry.Unfocus();


            // =================================================
            // SCROLL
            // =================================================

            await ScrollChatToBottom();


            // =================================================
            // THINKING
            // =================================================

            AddAIMessageToUI(
                "Thinking...",
                DateTime.Now.ToString("h:mm tt"));

            await ScrollChatToBottom();


            // =================================================
            // GEMINI / WEATHER
            // =================================================

            SolarMindContext context =
    await _contextService.BuildContextAsync(
        _stateService.LocationName,
        _stateService.Latitude,
        _stateService.Longitude,
        _stateService.Advisor);

            string aiResponse =
                await _geminiService.SendSolarCopilotMessageAsync(
                    userMessage,
                    context);


            // =================================================
            // REMOVE THINKING
            // =================================================

            if (ChatMessagesContainer.Children.Count > 0)
            {
                ChatMessagesContainer.Children.RemoveAt(
                    ChatMessagesContainer.Children.Count - 1);
            }


            // =================================================
            // SHOW AI RESPONSE
            // =================================================

            string aiTimestamp =
                DateTime.Now.ToString("h:mm tt");

            AddAIMessageToUI(
                aiResponse,
                aiTimestamp);


            // =================================================
            // SAVE AI RESPONSE
            // =================================================

            await _chatService.SaveMessageAsync(
                _currentChatId,
                "AI",
                aiResponse);


            // =================================================
            // SCROLL
            // =================================================

            await ScrollChatToBottom();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Copilot Error: {ex}");

            await DisplayAlert(
                "Error",
                $"Something went wrong:\n{ex.Message}",
                "OK");
        }
        finally
        {
            _isWaitingForResponse = false;
        }
    }


    // =========================================================
    // ADD USER MESSAGE
    // =========================================================

    private void AddUserMessageToUI(
        string message,
        string timestamp)
    {
        var messageBorder =
            new Border
            {
                BackgroundColor =
                    Color.FromArgb("#123B48"),

                Stroke =
                    Color.FromArgb("#0DD7D5"),

                StrokeThickness = 1,

                StrokeShape =
                    new RoundRectangle
                    {
                        CornerRadius = 24
                    },

                Padding =
                    new Thickness(22, 14),

                HorizontalOptions =
                    LayoutOptions.End,

                MaximumWidthRequest = 500
            };


        var messageLayout =
            new VerticalStackLayout
            {
                Spacing = 4
            };


        var messageLabel =
            new Label
            {
                Text = message,

                FontSize = 16,

                TextColor =
                    Color.FromArgb("#EEF5F8"),

                LineBreakMode =
                    LineBreakMode.WordWrap
            };


        var infoLayout =
            new HorizontalStackLayout
            {
                HorizontalOptions =
                    LayoutOptions.End,

                Spacing = 6
            };


        infoLayout.Children.Add(
            new Label
            {
                Text = timestamp,

                FontSize = 12,

                TextColor =
                    Color.FromArgb("#8FA9B4")
            });


        infoLayout.Children.Add(
            new Label
            {
                Text = "✓✓",

                FontSize = 13,

                TextColor =
                    Color.FromArgb("#20E5E3")
            });


        messageLayout.Children.Add(messageLabel);
        messageLayout.Children.Add(infoLayout);

        messageBorder.Content =
            messageLayout;

        ChatMessagesContainer.Children.Add(
            messageBorder);
    }


    // =========================================================
    // ADD AI MESSAGE
    // =========================================================

    private void AddAIMessageToUI(
        string message,
        string timestamp)
    {
        var row =
            new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition
                    {
                        Width = 54
                    },

                    new ColumnDefinition
                    {
                        Width = GridLength.Star
                    }
                },

                ColumnSpacing = 10
            };


        // =========================
        // ROBOT
        // =========================

        var robotBorder =
            new Border
            {
                WidthRequest = 54,

                HeightRequest = 54,

                BackgroundColor =
                    Color.FromArgb("#061D2A"),

                Stroke =
                    Color.FromArgb("#11DADA"),

                StrokeThickness = 1,

                StrokeShape =
                    new RoundRectangle
                    {
                        CornerRadius = 27
                    },

                VerticalOptions =
                    LayoutOptions.Start
            };


        var robotImage =
            new Image
            {
                Source = "robot.png",

                Aspect =
                    Aspect.AspectFit,

                Margin = 3
            };


        robotBorder.Content =
            robotImage;

        Grid.SetColumn(
            robotBorder,
            0);


        // =========================
        // AI BUBBLE
        // =========================

        var bubble =
            new Border
            {
                BackgroundColor =
                    Color.FromArgb("#102432"),

                Stroke =
                    Color.FromArgb("#1C3948"),

                StrokeThickness = 1,

                StrokeShape =
                    new RoundRectangle
                    {
                        CornerRadius = 24
                    },

                Padding =
                    new Thickness(15, 15),

                HorizontalOptions =
                    LayoutOptions.Fill
            };


        var content =
            new VerticalStackLayout
            {
                Spacing = 8
            };


        var messageLabel =
            new Label
            {
                Text = message,

                FontSize = 16,

                TextColor =
                    Color.FromArgb("#EDF3F7"),

                LineBreakMode =
                    LineBreakMode.WordWrap,

                LineHeight = 1.25
            };


        var timeLabel =
            new Label
            {
                Text = timestamp,

                FontSize = 12,

                TextColor =
                    Color.FromArgb("#8FA9B4")
            };


        content.Children.Add(messageLabel);
        content.Children.Add(timeLabel);

        bubble.Content =
            content;

        Grid.SetColumn(
            bubble,
            1);

        row.Children.Add(robotBorder);
        row.Children.Add(bubble);

        ChatMessagesContainer.Children.Add(row);
    }


    // =========================================================
    // LOAD PREVIOUS CHAT
    // =========================================================

    private async Task LoadChatHistoryFromFirebase()
    {
        try
        {
            var chatIds =
                await _chatService.GetAllChatIdsAsync();

            if (chatIds == null ||
                chatIds.Count == 0)
            {
                await DisplayAlert(
                    "Previous Chats",
                    "No previous chats found.",
                    "OK");

                return;
            }

            var chatTitles = new List<string>();
            var titleToChatId = new Dictionary<string, string>();

            foreach (var chatId in chatIds)
            {
                var messages =
                    await _chatService.GetMessagesForChatAsync(chatId);

                var firstUserMessage =
                    messages
                        .FirstOrDefault(m =>
                            string.Equals(
                                m.Sender,
                                "User",
                                StringComparison.OrdinalIgnoreCase))
                        ?.Text;

                string title =
                    GetChatTitle(firstUserMessage);

                string originalTitle = title;
                int counter = 2;

                while (titleToChatId.ContainsKey(title))
                {
                    title =
                        $"{originalTitle} ({counter})";

                    counter++;
                }

                chatTitles.Add(title);
                titleToChatId[title] = chatId;
            }

            string selectedTitle =
                await DisplayActionSheet(
                    "Previous Chats",
                    "Cancel",
                    null,
                    chatTitles.ToArray());

            if (string.IsNullOrWhiteSpace(selectedTitle) ||
                selectedTitle == "Cancel")
            {
                return;
            }

            if (!titleToChatId.TryGetValue(
                    selectedTitle,
                    out string? selectedChat))
            {
                return;
            }

            // =========================
            // SET CURRENT CHAT
            // =========================

            _currentChatId =
                selectedChat;

            _hasStartedChat = true;

            // =========================
            // CLEAR CURRENT MESSAGES
            // =========================

            ChatMessagesContainer.Children.Clear();

            // =========================
            // HIDE SUGGESTIONS
            // =========================

            SuggestedQuestionsContainer.IsVisible =
                false;

            // =========================
            // LOAD SELECTED CHAT
            // =========================

            var selectedMessages =
                await _chatService.GetMessagesForChatAsync(
                    selectedChat);

            // =========================
            // SHOW MESSAGES IN CHAT UI
            // =========================

            foreach (var message in selectedMessages)
            {
                string timestamp =
                    FormatTimestamp(
                        message.Timestamp);

                if (message.Sender.Equals(
                    "User",
                    StringComparison.OrdinalIgnoreCase))
                {
                    AddUserMessageToUI(
                        message.Text,
                        timestamp);
                }
                else if (
                    message.Sender.Equals(
                        "AI",
                        StringComparison.OrdinalIgnoreCase) ||
                    message.Sender.Equals(
                        "Assistant",
                        StringComparison.OrdinalIgnoreCase))
                {
                    AddAIMessageToUI(
                        message.Text,
                        timestamp);
                }
            }

            // =========================
            // SCROLL TO BOTTOM
            // =========================

            await ScrollChatToBottom();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Error",
                $"Could not load history: {ex.Message}",
                "OK");
        }
    }

    private string GetChatTitle(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "Solar Copilot Chat";

        string text =
            message.ToLowerInvariant();

        if (text.Contains("panel") &&
            (text.Contains("how many") ||
             text.Contains("count") ||
             text.Contains("number")))
        {
            return "Solar Panel Count";
        }

        if (text.Contains("weather") ||
            text.Contains("temperature") ||
            text.Contains("forecast"))
        {
            return "Today's Weather";
        }

        if (text.Contains("clean") ||
            text.Contains("maintenance") ||
            text.Contains("maintain"))
        {
            return "Panel Maintenance";
        }

        if (text.Contains("power") ||
            text.Contains("energy") ||
            text.Contains("production") ||
            text.Contains("generate"))
        {
            return "Solar Energy Production";
        }

        string cleanText =
            message.Trim();

        if (cleanText.Length > 35)
            cleanText =
                cleanText.Substring(0, 35) + "...";

        return cleanText;
    }


    // =========================================================
    // FORMAT TIMESTAMP
    // =========================================================

    private string FormatTimestamp(
        string timestamp)
    {
        if (DateTime.TryParse(
            timestamp,
            out DateTime dateTime))
        {
            return dateTime
                .ToLocalTime()
                .ToString("h:mm tt");
        }

        return string.Empty;
    }


    // =========================================================
    // SCROLL TO BOTTOM
    // =========================================================

    private async Task ScrollChatToBottom()
    {
        await MainThread.InvokeOnMainThreadAsync(
            async () =>
            {
                await Task.Delay(100);

                try
                {
                    await ChatScrollView.ScrollToAsync(
                        0,
                        ContentLayout.Height,
                        true);
                }
                catch
                {
                }
            });
    }


    // =========================================================
    // TYPING
    // =========================================================

    private void MessageEntry_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        if (_hasStartedChat)
        {
            SuggestedQuestionsContainer.IsVisible = false;
            return;
        }

        SuggestedQuestionsContainer.IsVisible =
            string.IsNullOrWhiteSpace(e.NewTextValue);
    }


    // =========================================================
    // INPUT FOCUSED
    // =========================================================

    private void MessageEntry_Focused(
        object? sender,
        FocusEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(
            async () =>
            {
                await Task.Delay(250);

                await ScrollChatToBottom();
            });
    }


    // =========================================================
    // INPUT UNFOCUSED
    // =========================================================

    private void MessageEntry_Unfocused(
        object? sender,
        FocusEventArgs e)
    {
        // Android AdjustResize handles the keyboard.
    }


    // =========================================================
    // PLUS
    // =========================================================

    private async void OnPlusButtonClicked(
        object sender,
        TappedEventArgs e)
    {
        string action =
            await DisplayActionSheet(
                "Attach",
                "Cancel",
                null,
                "Photo",
                "File");


        if (action == "Photo")
        {
            // Add photo picker later.
        }
        else if (action == "File")
        {
            // Add file picker later.
        }
    }


    // =========================================================
    // MICROPHONE
    // =========================================================

    private async void OnMicrophoneClicked(
    object sender,
    EventArgs e)
    {
        try
        {
            PermissionStatus microphonePermission =
                await Permissions.RequestAsync<Permissions.Microphone>();

            if (microphonePermission != PermissionStatus.Granted)
            {
                await DisplayAlert(
                    "Microphone Permission",
                    "Please allow microphone access to use voice input.",
                    "OK");

                return;
            }

            bool speechPermission =
                await SpeechToText.Default.RequestPermissions(
                    CancellationToken.None);

            if (!speechPermission)
            {
                await DisplayAlert(
                    "Speech Permission",
                    "Speech recognition permission was not granted.",
                    "OK");

                return;
            }

            SpeechToText.Default.RecognitionResultCompleted +=
                OnSpeechRecognitionCompleted;

            await SpeechToText.Default.StartListenAsync(
                new SpeechToTextOptions
                {
                    Culture = CultureInfo.CurrentCulture,
                    ShouldReportPartialResults = true
                },
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Voice Input Error",
                ex.Message,
                "OK");
        }
    }
    private async void OnSpeechRecognitionCompleted(
    object? sender,
    SpeechToTextRecognitionResultCompletedEventArgs e)
    {
        try
        {
            SpeechToText.Default.RecognitionResultCompleted -=
                OnSpeechRecognitionCompleted;

            SpeechToTextResult result =
                e.RecognitionResult;

            if (!result.IsSuccessful)
            {
                await DisplayAlert(
                    "Voice Input",
                    result.Exception?.Message ??
                    "Unable to recognize speech.",
                    "OK");

                return;
            }

            if (!string.IsNullOrWhiteSpace(result.Text))
            {
                MessageEntry.Text = result.Text;
                MessageEntry.Focus();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Voice Input Error",
                ex.Message,
                "OK");
        }
    }


    // =========================================================
    // SUGGESTION 1
    // =========================================================

    private void OnSuggestion1Clicked(
        object sender,
        TappedEventArgs e)
    {
        SendSuggestion(
            "What is the current status of my solar panels?");
    }


    // =========================================================
    // SUGGESTION 2
    // =========================================================

    private void OnSuggestion2Clicked(
        object sender,
        TappedEventArgs e)
    {
        SendSuggestion(
            "How much power are my solar panels generating?");
    }


    // =========================================================
    // SUGGESTION 3
    // =========================================================

    private void OnSuggestion3Clicked(
        object sender,
        TappedEventArgs e)
    {
        SendSuggestion(
            "Are there any problems with my solar panels?");
    }


    // =========================================================
    // SUGGESTION 4
    // =========================================================

    private void OnSuggestion4Clicked(
        object sender,
        TappedEventArgs e)
    {
        SendSuggestion(
            "How can I improve my solar energy production?");
    }


    // =========================================================
    // SEND SUGGESTION
    // =========================================================

    private void SendSuggestion(
        string question)
    {
        MessageEntry.Text =
            question;

        SuggestedQuestionsContainer.IsVisible =
            false;

        MessageEntry.Focus();
    }


    // =========================================================
    // WEATHER QUESTION DETECTION
    // =========================================================

    private bool IsWeatherQuestion(
        string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return false;


        string text =
            message.ToLowerInvariant();


        string[] weatherKeywords =
        {
            "weather",
            "temperature",
            "rain",
            "raining",
            "wind",
            "humidity",
            "forecast",
            "sunny",
            "cloudy",
            "hot",
            "cold",
            "uv",

            "الطقس",
            "الجو",
            "درجة الحرارة",
            "حرارة",
            "مطر",
            "تمطر",
            "رياح",
            "رطوبة",
            "توقعات الطقس",
            "مشمس",
            "غائم",
            "حر",
            "برد"
        };


        return weatherKeywords.Any(
            keyword =>
                text.Contains(keyword));
    }
}