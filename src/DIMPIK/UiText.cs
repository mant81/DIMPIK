using System.Text;

namespace DIMPIK;

internal static class UiText
{
    private static readonly string EditorFolder = Path.GetDirectoryName(typeof(UiText).Assembly.Location)!;
    private static readonly string Root = Path.GetFileName(EditorFolder).Equals("editor", StringComparison.OrdinalIgnoreCase)
        ? Path.GetDirectoryName(EditorFolder)! : EditorFolder;
    private static Dictionary<string, string> strings = Load("ko");
    public static bool English { get; private set; }

    public static bool Initialize(int preference)
    {
        bool english = preference == 2 || (preference != 1 && InstalledEnglish());
        bool changed = English != english;
        if (changed) strings = Load(english ? "en" : "ko");
        English = english;
        System.Globalization.CultureInfo.CurrentUICulture = new(English ? "en-US" : "ko-KR");
        return changed;
    }

    internal static string? KeyFor(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        // Distinct keys may have identical translations, e.g. Save and SaveLabel.
        string? match = null;
        bool ambiguous = false;
        foreach (var pair in strings)
        {
            if (ReferenceEquals(pair.Value, value)) return pair.Key;
            if (pair.Value != value) continue;
            ambiguous |= match != null;
            match = pair.Key;
        }
        return ambiguous ? null : match;
    }

    internal static string Get(string key) => strings[key];

    private static readonly string LanguageFile = Path.Combine(Root, "language.ini");

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetPrivateProfileInt(string section, string key, int fallback, string path);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetPrivateProfileString(string section, string key, string fallback,
        StringBuilder value, int capacity, string path);

    internal static int LanguageInstallId => GetPrivateProfileInt("UI", "LanguageInstallId", 0, LanguageFile);

    private static bool InstalledEnglish()
    {
        var language = new StringBuilder(16);
        GetPrivateProfileString("UI", "Language", "korean", language, language.Capacity, LanguageFile);
        return language.ToString().Equals("english", StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, string> Load(string code)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        void Read(TextReader reader)
        {
            while (reader.ReadLine() is string line)
            {
                int split = line.IndexOf('=');
                if (split <= 0 || line[0] == ';' || split == line.Length - 1) continue;
                result[line[..split]] = line[(split + 1)..].Replace("\\n", "\n").Replace("\\s", " ");
            }
        }
        using var embedded = typeof(UiText).Assembly.GetManifestResourceStream($"DIMPIK.langs.{code}.ini")!;
        using (var reader = new StreamReader(embedded)) Read(reader);
        try
        {
            using var reader = new StreamReader(Path.Combine(Root, "langs", code + ".ini"), Encoding.UTF8);
            Read(reader);
        }
        catch (IOException) { /* Use the embedded language when the file is unavailable. */ }
        catch (UnauthorizedAccessException) { }
        return result;
    }

    public static string Format(string template, params object[] values)
    {
        try { return string.Format(template, values); }
        catch (FormatException) { return template; }
    }

    public static string DIMPIK => strings[nameof(DIMPIK)];
    public static string MainToolbar => strings[nameof(MainToolbar)];
    public static string SegoeUI => strings[nameof(SegoeUI)];
    public static string MainMenu => strings[nameof(MainMenu)];
    public static string CouldNotSaveViewSettings => strings[nameof(CouldNotSaveViewSettings)];
    public static string File => strings[nameof(File)];
    public static string Open => strings[nameof(Open)];
    public static string Save => strings[nameof(Save)];
    public static string Print => strings[nameof(Print)];
    public static string ImageProperties => strings[nameof(ImageProperties)];
    public static string Help => strings[nameof(Help)];
    public static string Close => strings[nameof(Close)];
    public static string CloseAllCaptures => strings[nameof(CloseAllCaptures)];
    public static string Exit => strings[nameof(Exit)];
    public static string Edit => strings[nameof(Edit)];
    public static string Cut => strings[nameof(Cut)];
    public static string Copy => strings[nameof(Copy)];
    public static string Paste => strings[nameof(Paste)];
    public static string View => strings[nameof(View)];
    public static string Rulers => strings[nameof(Rulers)];
    public static string Grid => strings[nameof(Grid)];
    public static string StatusBar => strings[nameof(StatusBar)];
    public static string ShowToolbar => strings[nameof(ShowToolbar)];
    public static string HideToolbar => strings[nameof(HideToolbar)];
    public static string ExportImage => strings[nameof(ExportImage)];
    public static string Undo => strings[nameof(Undo)];
    public static string Redo => strings[nameof(Redo)];
    public static string Rotate90Clockwise => strings[nameof(Rotate90Clockwise)];
    public static string Settings => strings[nameof(Settings)];
    public static string Capture => strings[nameof(Capture)];
    public static string CaptureRegion => strings[nameof(CaptureRegion)];
    public static string FullScreen => strings[nameof(FullScreen)];
    public static string UseTheDefaultCaptureModeRight => strings[nameof(UseTheDefaultCaptureModeRight)];
    public static string ChooseCaptureMode => strings[nameof(ChooseCaptureMode)];
    public static string StrokeWidth => strings[nameof(StrokeWidth)];
    public static string Fit => strings[nameof(Fit)];
    public static string Shape => strings[nameof(Shape)];
    public static string ClickToAddANumberAnd => strings[nameof(ClickToAddANumberAnd)];
    public static string Select => strings[nameof(Select)];
    public static string Annotate => strings[nameof(Annotate)];
    public static string Pen => strings[nameof(Pen)];
    public static string Marker => strings[nameof(Marker)];
    public static string Text => strings[nameof(Text)];
    public static string Number => strings[nameof(Number)];
    public static string Crop => strings[nameof(Crop)];
    public static string CropSelection => strings[nameof(CropSelection)];
    public static string Effects => strings[nameof(Effects)];
    public static string DragToCropPressEnterTo => strings[nameof(DragToCropPressEnterTo)];
    public static string Mosaic => strings[nameof(Mosaic)];
    public static string Blur => strings[nameof(Blur)];
    public static string EditImage => strings[nameof(EditImage)];
    public static string Rotate => strings[nameof(Rotate)];
    public static string Rotate90ClockwiseLabel => strings[nameof(Rotate90ClockwiseLabel)];
    public static string RotateTheImageAndAnnotations90 => strings[nameof(RotateTheImageAndAnnotations90)];
    public static string Resize => strings[nameof(Resize)];
    public static string ResizeImage => strings[nameof(ResizeImage)];
    public static string CoverTheAreaWithSquarePixels => strings[nameof(CoverTheAreaWithSquarePixels)];
    public static string AdjustTheRadiusToSoftenDetails => strings[nameof(AdjustTheRadiusToSoftenDetails)];
    public static string Region => strings[nameof(Region)];
    public static string CopyArea => strings[nameof(CopyArea)];
    public static string CopySelectedArea => strings[nameof(CopySelectedArea)];
    public static string PasteImage => strings[nameof(PasteImage)];
    public static string Clipboard => strings[nameof(Clipboard)];
    public static string ShowCopiedAreas => strings[nameof(ShowCopiedAreas)];
    public static string ReleaseToCopyTheAreaPress => strings[nameof(ReleaseToCopyTheAreaPress)];
    public static string PasteTheClipboardImageAsA => strings[nameof(PasteTheClipboardImageAsA)];
    public static string Color => strings[nameof(Color)];
    public static string CustomColor => strings[nameof(CustomColor)];
    public static string ShapeType => strings[nameof(ShapeType)];
    public static string Rectangle => strings[nameof(Rectangle)];
    public static string Ellipse => strings[nameof(Ellipse)];
    public static string RoundedRectangle => strings[nameof(RoundedRectangle)];
    public static string Line => strings[nameof(Line)];
    public static string Arrow => strings[nameof(Arrow)];
    public static string Triangle => strings[nameof(Triangle)];
    public static string ShapeLabel => strings[nameof(ShapeLabel)];
    public static string Fill => strings[nameof(Fill)];
    public static string Dash => strings[nameof(Dash)];
    public static string FillColor => strings[nameof(FillColor)];
    public static string Bold => strings[nameof(Bold)];
    public static string FontSize => strings[nameof(FontSize)];
    public static string ApplyCrop => strings[nameof(ApplyCrop)];
    public static string Cancel => strings[nameof(Cancel)];
    public static string EffectSizePx => strings[nameof(EffectSizePx)];
    public static string EffectSize => strings[nameof(EffectSize)];
    public static string Duplicate => strings[nameof(Duplicate)];
    public static string Delete => strings[nameof(Delete)];
    public static string AnnotationProperties => strings[nameof(AnnotationProperties)];
    public static string StrokeColor => strings[nameof(StrokeColor)];
    public static string LineWidth => strings[nameof(LineWidth)];
    public static string FillShape => strings[nameof(FillShape)];
    public static string Size => strings[nameof(Size)];
    public static string LineSize => strings[nameof(LineSize)];
    public static string BlockSizePx => strings[nameof(BlockSizePx)];
    public static string RadiusPx => strings[nameof(RadiusPx)];
    public static string MosaicBlockSize => strings[nameof(MosaicBlockSize)];
    public static string BlurRadius => strings[nameof(BlurRadius)];
    public static string DragToSelectAnAreaRelease => strings[nameof(DragToSelectAnAreaRelease)];
    public static string DragToSelectAnAreaEsc => strings[nameof(DragToSelectAnAreaEsc)];
    public static string DoubleClickToEditDeleteTo => strings[nameof(DoubleClickToEditDeleteTo)];
    public static string DragToMoveDragHandlesTo => strings[nameof(DragToMoveDragHandlesTo)];
    public static string ClickToAddANumber => strings[nameof(ClickToAddANumber)];
    public static string ClickToEnterTextCtrlEnter => strings[nameof(ClickToEnterTextCtrlEnter)];
    public static string DragToAnnotateEscToSelect => strings[nameof(DragToAnnotateEscToSelect)];
    public static string ClickAnObjectOrChooseA => strings[nameof(ClickAnObjectOrChooseA)];
    public static string DuplicateSelectionCtrlD => strings[nameof(DuplicateSelectionCtrlD)];
    public static string ToolProperties => strings[nameof(ToolProperties)];
    public static string DuplicateSelection => strings[nameof(DuplicateSelection)];
    public static string DeleteSelection => strings[nameof(DeleteSelection)];
    public static string ClipboardHistory => strings[nameof(ClipboardHistory)];
    public static string ChooseAToolAndDragOn => strings[nameof(ChooseAToolAndDragOn)];
    public static string OpenImage => strings[nameof(OpenImage)];
    public static string ImageInfo => strings[nameof(ImageInfo)];
    public static string ImageDimensions => strings[nameof(ImageDimensions)];
    public static string FileSize => strings[nameof(FileSize)];
    public static string ZoomOut => strings[nameof(ZoomOut)];
    public static string ZoomLevel => strings[nameof(ZoomLevel)];
    public static string FitToWindow => strings[nameof(FitToWindow)];
    public static string ZoomIn => strings[nameof(ZoomIn)];
    public static string FullScreenF11 => strings[nameof(FullScreenF11)];
    public static string GalleryClosedCouldNotSaveSettings => strings[nameof(GalleryClosedCouldNotSaveSettings)];
    public static string OpenDIMPIK => strings[nameof(OpenDIMPIK)];
    public static string CaptureFullScreen => strings[nameof(CaptureFullScreen)];
    public static string CaptureARegionOrTheFull => strings[nameof(CaptureARegionOrTheFull)];
    public static string SomeGlobalShortcutsAreUnavailableChange => strings[nameof(SomeGlobalShortcutsAreUnavailableChange)];
    public static string CouldNotSaveYourSession => strings[nameof(CouldNotSaveYourSession)];
    public static string OpenLabel => strings[nameof(OpenLabel)];
    public static string SaveCtrlS => strings[nameof(SaveCtrlS)];
    public static string CopyCompositeImageCtrlC => strings[nameof(CopyCompositeImageCtrlC)];
    public static string UndoCtrlZ => strings[nameof(UndoCtrlZ)];
    public static string RedoCtrlY => strings[nameof(RedoCtrlY)];
    public static string OriginalSavedTo => strings[nameof(OriginalSavedTo)];
    public static string AutoSaveFailedTheCaptureRemains => strings[nameof(AutoSaveFailedTheCaptureRemains)];
    public static string ImagesPngJpgJpegBmp => strings[nameof(ImagesPngJpgJpegBmp)];
    public static string PNGImagePng => strings[nameof(PNGImagePng)];
    public static string ClickCopyAreaAndDragTo => strings[nameof(ClickCopyAreaAndDragTo)];
    public static string AreaCopiedPressCtrlVIn => strings[nameof(AreaCopiedPressCtrlVIn)];
    public static string SelectAnAnnotationToCut => strings[nameof(SelectAnAnnotationToCut)];
    public static string AnnotationCopied => strings[nameof(AnnotationCopied)];
    public static string AnnotationPasted => strings[nameof(AnnotationPasted)];
    public static string NoImageOnTheClipboard => strings[nameof(NoImageOnTheClipboard)];
    public static string CaptureCopiedPressCtrlVTo => strings[nameof(CaptureCopiedPressCtrlVTo)];
    public static string ResizeCanvasOrImage => strings[nameof(ResizeCanvasOrImage)];
    public static string ResizeCanvasOnlyKeepImageSize => strings[nameof(ResizeCanvasOnlyKeepImageSize)];
    public static string KeepAspectRatio => strings[nameof(KeepAspectRatio)];
    public static string Apply => strings[nameof(Apply)];
    public static string WidthPx => strings[nameof(WidthPx)];
    public static string HeightPx => strings[nameof(HeightPx)];
    public static string Image => strings[nameof(Image)];
    public static string CouldNotOpenSettings => strings[nameof(CouldNotOpenSettings)];
    public static string ShortcutRegistrationFailedPreviousKeysRestored => strings[nameof(ShortcutRegistrationFailedPreviousKeysRestored)];
    public static string SomeShortcutsCouldNotBeRestored => strings[nameof(SomeShortcutsCouldNotBeRestored)];
    public static string CouldNotSaveSettings => strings[nameof(CouldNotSaveSettings)];
    public static string CouldNotRestoreShortcuts => strings[nameof(CouldNotRestoreShortcuts)];
    public static string SelectAnAnnotationFirst => strings[nameof(SelectAnAnnotationFirst)];
    public static string ThereIsNoAreaToApply => strings[nameof(ThereIsNoAreaToApply)];
    public static string TooManyEditsOrAnnotationsIn => strings[nameof(TooManyEditsOrAnnotationsIn)];
    public static string TheDIMPIKIconIsMissing => strings[nameof(TheDIMPIKIconIsMissing)];
    public static string AnErrorOccurredCheckTheLog => strings[nameof(AnErrorOccurredCheckTheLog)];
    public static string EnterTheFullPathToThe => strings[nameof(EnterTheFullPathToThe)];
    public static string VerticalRulerPx => strings[nameof(VerticalRulerPx)];
    public static string HorizontalRulerPx => strings[nameof(HorizontalRulerPx)];
    public static string CaptureTabs => strings[nameof(CaptureTabs)];
    public static string ClickATabToSwitchOr => strings[nameof(ClickATabToSwitchOr)];
    public static string Gallery => strings[nameof(Gallery)];
    public static string CloseGallery => strings[nameof(CloseGallery)];
    public static string EditNumber => strings[nameof(EditNumber)];
    public static string FileTruncated => strings[nameof(FileTruncated)];
    public static string Minimize => strings[nameof(Minimize)];
    public static string MaximizeRestore => strings[nameof(MaximizeRestore)];
    public static string License => strings[nameof(License)];
    public static string OpenSource => strings[nameof(OpenSource)];
    public static string CouldNotReleaseThePreviousShortcut => strings[nameof(CouldNotReleaseThePreviousShortcut)];
    public static string ThisShortcutIsUnavailable => strings[nameof(ThisShortcutIsUnavailable)];
    public static string AvailableAlreadyRegisteredByDIMPIK => strings[nameof(AvailableAlreadyRegisteredByDIMPIK)];
    public static string CouldNotReleaseTheTestShortcut => strings[nameof(CouldNotReleaseTheTestShortcut)];
    public static string AvailableConfirmedByWindows => strings[nameof(AvailableConfirmedByWindows)];
    public static string Modifiers => strings[nameof(Modifiers)];
    public static string Key => strings[nameof(Key)];
    public static string None => strings[nameof(None)];
    public static string ImagesCanContainUpTo64 => strings[nameof(ImagesCanContainUpTo64)];
    public static string ImagesMustBe64MiBOr => strings[nameof(ImagesMustBe64MiBOr)];
    public static string InvalidSavedImageSize => strings[nameof(InvalidSavedImageSize)];
    public static string SavedImageExceeds64MiB => strings[nameof(SavedImageExceeds64MiB)];
    public static string UnsupportedBMPHeader => strings[nameof(UnsupportedBMPHeader)];
    public static string CorruptJPEGHeader => strings[nameof(CorruptJPEGHeader)];
    public static string InvalidJPEGSegmentSize => strings[nameof(InvalidJPEGSegmentSize)];
    public static string CorruptJPEGDimensions => strings[nameof(CorruptJPEGDimensions)];
    public static string CannotReadJPEGDimensionsOrMetadata => strings[nameof(CannotReadJPEGDimensionsOrMetadata)];
    public static string OnlyPNGJPEGAndBMPImages => strings[nameof(OnlyPNGJPEGAndBMPImages)];
    public static string TruncatedImageHeader => strings[nameof(TruncatedImageHeader)];
    public static string ImageExceedsThePixelOrDimension => strings[nameof(ImageExceedsThePixelOrDimension)];
    public static string DIMPIKSettings => strings[nameof(DIMPIKSettings)];
    public static string CaptureShortcutsArePausedWhileSettings => strings[nameof(CaptureShortcutsArePausedWhileSettings)];
    public static string CapturePreferences => strings[nameof(CapturePreferences)];
    public static string CaptureLabel => strings[nameof(CaptureLabel)];
    public static string DefaultCaptureMode => strings[nameof(DefaultCaptureMode)];
    public static string DefaultCaptureModeLabel => strings[nameof(DefaultCaptureModeLabel)];
    public static string RegionDragToSelect => strings[nameof(RegionDragToSelect)];
    public static string FullScreenMonitorUnderThePointer => strings[nameof(FullScreenMonitorUnderThePointer)];
    public static string Shortcuts => strings[nameof(Shortcuts)];
    public static string ChooseYourCaptureShortcuts => strings[nameof(ChooseYourCaptureShortcuts)];
    public static string CaptureRegionLabel => strings[nameof(CaptureRegionLabel)];
    public static string CaptureFullScreenLabel => strings[nameof(CaptureFullScreenLabel)];
    public static string CopyAfterCapture => strings[nameof(CopyAfterCapture)];
    public static string CopyTheOriginalImageToThe => strings[nameof(CopyTheOriginalImageToThe)];
    public static string AutoSaveOriginalCapturesPNG => strings[nameof(AutoSaveOriginalCapturesPNG)];
    public static string AutoSave => strings[nameof(AutoSave)];
    public static string AutoSaveFolder => strings[nameof(AutoSaveFolder)];
    public static string Browse => strings[nameof(Browse)];
    public static string SelectAFolderForOriginalCaptures => strings[nameof(SelectAFolderForOriginalCaptures)];
    public static string OriginalsAreSavedImmediatelyPressCtrl => strings[nameof(OriginalsAreSavedImmediatelyPressCtrl)];
    public static string General => strings[nameof(General)];
    public static string StartDIMPIKWhenISignIn => strings[nameof(StartDIMPIKWhenISignIn)];
    public static string StartupTaskMissing => strings[nameof(StartupTaskMissing)];
    public static string StartupManaged => strings[nameof(StartupManaged)];
    public static string Startup => strings[nameof(Startup)];
    public static string AppliesImmediatelyDIMPIKStartsInThe => strings[nameof(AppliesImmediatelyDIMPIKStartsInThe)];
    public static string InstallDIMPIKToEnableStartupAt => strings[nameof(InstallDIMPIKToEnableStartupAt)];
    public static string ShowGalleryAtTheBottom => strings[nameof(ShowGalleryAtTheBottom)];
    public static string ClickAThumbnailToSwitchTabs => strings[nameof(ClickAThumbnailToSwitchTabs)];
    public static string SaveLabel => strings[nameof(SaveLabel)];
    public static string CheckAgain => strings[nameof(CheckAgain)];
    public static string CouldNotChangeStartupSettings => strings[nameof(CouldNotChangeStartupSettings)];
    public static string TheTwoCaptureShortcutsAreIdentical => strings[nameof(TheTwoCaptureShortcutsAreIdentical)];
    public static string ShortcutUnavailableCheckTheShortcutsTab => strings[nameof(ShortcutUnavailableCheckTheShortcutsTab)];
    public static string CouldNotVerifySaveFolder => strings[nameof(CouldNotVerifySaveFolder)];
    public static string ChooseTwoDifferentShortcuts => strings[nameof(ChooseTwoDifferentShortcuts)];
    public static string CopiedAreas => strings[nameof(CopiedAreas)];
    public static string PasteIntoCurrentTab => strings[nameof(PasteIntoCurrentTab)];
    public static string RecentArea => strings[nameof(RecentArea)];
    public static string CloseClipboardPanel => strings[nameof(CloseClipboardPanel)];
    public static string Remove => strings[nameof(Remove)];
    public static string ClearAll => strings[nameof(ClearAll)];
    public static string LicenseResourceMissing => strings[nameof(LicenseResourceMissing)];
    public static string DragToSelect => strings[nameof(DragToSelect)];
    public static string ShiftForSquareEscOrRight => strings[nameof(ShiftForSquareEscOrRight)];
    public static string SettingsExceed1MiB => strings[nameof(SettingsExceed1MiB)];
    public static string ASessionCanHoldUpTo => strings[nameof(ASessionCanHoldUpTo)];
    public static string InvalidSessionFileSize => strings[nameof(InvalidSessionFileSize)];
    public static string SessionChangedOrCannotBeDecrypted => strings[nameof(SessionChangedOrCannotBeDecrypted)];
    public static string SessionExceeds128MiB => strings[nameof(SessionExceeds128MiB)];
    public static string EmptyEditorState => strings[nameof(EmptyEditorState)];
    public static string TabsAndScrollPositionsDoNot => strings[nameof(TabsAndScrollPositionsDoNot)];
    public static string TooManyRedoEntries => strings[nameof(TooManyRedoEntries)];
    public static string TooManyAnnotationsInTheSession => strings[nameof(TooManyAnnotationsInTheSession)];
    public static string InvalidSessionListFormatOrCount => strings[nameof(InvalidSessionListFormatOrCount)];
    public static string InvalidSessionTab => strings[nameof(InvalidSessionTab)];
    public static string InvalidSessionImageFormat => strings[nameof(InvalidSessionImageFormat)];
    public static string TotalImageSizeExceedsTheSession => strings[nameof(TotalImageSizeExceedsTheSession)];
    public static string TooManyAnnotations => strings[nameof(TooManyAnnotations)];
    public static string InvalidAnnotationData => strings[nameof(InvalidAnnotationData)];
    public static string InvalidPenPath => strings[nameof(InvalidPenPath)];
    public static string InvalidMosaicOrBlurSettings => strings[nameof(InvalidMosaicOrBlurSettings)];
    public static string InvalidDocumentData => strings[nameof(InvalidDocumentData)];
    public static string InvalidUndoData => strings[nameof(InvalidUndoData)];
    public static string InvalidRedoData => strings[nameof(InvalidRedoData)];
    public static string InvalidScrollPosition => strings[nameof(InvalidScrollPosition)];
    public static string InstallDIMPIKToConfigureStartup => strings[nameof(InstallDIMPIKToConfigureStartup)];
    public static string InstallationPathTooLong => strings[nameof(InstallationPathTooLong)];
    public static string CouldNotVerifyStartupRegistration => strings[nameof(CouldNotVerifyStartupRegistration)];
    public static string EnableDIMPIKInWindowsSettingsApps => strings[nameof(EnableDIMPIKInWindowsSettingsApps)];
    public static string CaptureAndEditInOnePlace => strings[nameof(CaptureAndEditInOnePlace)];
    public static string CaptureEditShare => strings[nameof(CaptureEditShare)];
    public static string VersionTitle => strings[nameof(VersionTitle)];
    public static string SwatchName => strings[nameof(SwatchName)];
    public static string MosaicHint => strings[nameof(MosaicHint)];
    public static string BlurHint => strings[nameof(BlurHint)];
    public static string CopyHint => strings[nameof(CopyHint)];
    public static string CropHint => strings[nameof(CropHint)];
    public static string ActionFailed => strings[nameof(ActionFailed)];
    public static string CaptureFailed => strings[nameof(CaptureFailed)];
    public static string SaveFailed => strings[nameof(SaveFailed)];
    public static string ImageDetails => strings[nameof(ImageDetails)];
    public static string SavePrompt => strings[nameof(SavePrompt)];
    public static string FileSizeValue => strings[nameof(FileSizeValue)];
    public static string HotkeyError => strings[nameof(HotkeyError)];
    public static string LegacyFileTooLarge => strings[nameof(LegacyFileTooLarge)];
    public static string AreaCount => strings[nameof(AreaCount)];
    public static string ZoomInfo => strings[nameof(ZoomInfo)];
    public static string OpenSourceBody => strings[nameof(OpenSourceBody)];
    public static string StoreBody => strings[nameof(StoreBody)];
    public static string Language => strings[nameof(Language)];
    public static string DefaultLanguage => strings[nameof(DefaultLanguage)];
    public static string TrayConflict => strings[nameof(TrayConflict)];
    public static string TrayError => strings[nameof(TrayError)];
}
