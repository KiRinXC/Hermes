using Hermes.Tests;
using Hermes.Tests.Apps;
using Hermes.Tests.Infrastructure;
using Hermes.Tests.Input;
using Hermes.Tests.Overlay;
using Hermes.Tests.Selection;
using Hermes.Tests.Settings;
using Hermes.Tests.Shell;
using Hermes.Tests.Startup;
using Hermes.Tests.Translation;
using Hermes.Tests.Tray;
using Hermes.Tests.UI;

var suite = new TestSuite();
if (args.Contains("--live-translation", StringComparer.Ordinal))
{
    LiveTranslationTests.Register(suite);
    suite.Run();
    return;
}

CodexAuthSwitchSyncTests.Register(suite);
SettingsTests.Register(suite);
RedactorTests.Register(suite);
UserDataMigrationTests.Register(suite);
SelectionTextValidatorTests.Register(suite);
SelectionCandidateServiceTests.Register(suite);
SelectionReadResponsivenessTests.Register(suite);
NllbCommunityTranslationServiceTests.Register(suite);
VolcengineWebTranslationServiceTests.Register(suite);
ProviderRoutingTranslationServiceTests.Register(suite);
OverlayExperienceTests.Register(suite);
PopupMarkdownRendererTests.Register(suite);
HotkeyGestureTests.Register(suite);
MouseHookServiceTests.Register(suite);
KeyboardModifierStateTests.Register(suite);
TranslationCoordinatorTests.Register(suite);
TriggerDiagnosticsServiceTests.Register(suite);
SettingsWindowOptionTests.Register(suite);
TrayServiceTests.Register(suite);
StartupExperienceTests.Register(suite);
TypographyTests.Register(suite);
RoundedWindowTests.Register(suite);

suite.Run();
