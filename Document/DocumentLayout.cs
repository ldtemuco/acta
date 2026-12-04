namespace ACTA.Document;

public static class DocumentLayout
{
    private const double TwipsPerInch = 1440.0;
    private const double CentimetersPerInch = 2.54;
    private const double PointsPerInch = 72.0;
    private const long EmusPerInch = 914400;

    // Dimensiones generales

    public const double PageWidthCm = 21.59;
    public const double PageHeightCm = 33.02;
    public const double MarginCm = 1.0;
    public const double CellPaddingCm = 0.1;

    public const double ContentWidthCm = PageWidthCm - MarginCm * 2;

    public const double ContentHeightCm = PageHeightCm - MarginCm * 2;

    // Hora de inicio y término
    public const double TimeLabelWidthCm = 3.918;

    public const double TimeValueWidthCm = 2.743;

    public const double TimeRowHeightCm = 0.57;

    public static readonly int TimeLabelWidth = CmToTwips(TimeLabelWidthCm);

    public static readonly int TimeValueWidth = CmToTwips(TimeValueWidthCm);

    public static readonly int TimeRowHeight = CmToTwips(TimeRowHeightCm);

    public static readonly int TimeTableWidth = TimeLabelWidth + TimeValueWidth;


    // Desarrollo de la reunión

    public const double SectionContentHeightCm = 5.2;

    // Participantes

    public const int ParticipantsPerPage = 20;

    public const double ParticipantRowHeightCm = 1.0;

    public const double ParticipantNameWidthCm = 5.99;
    public const double ParticipantRoleWidthCm = 4.75;
    public const double ParticipantRunWidthCm = 2.50;
    public const double ParticipantPhoneWidthCm = 2.75;
    public const double ParticipantSignatureWidthCm = 3.60;

    // Logotipo

    public const double LogoWidthCm = 1.54;
    public const double LogoHeightCm = 2.00;

    // Dimensiones en Twips

    public static readonly int PageWidth =
        CmToTwips(PageWidthCm);

    public static readonly int PageHeight =
        CmToTwips(PageHeightCm);

    public static readonly int MarginTop =
        CmToTwips(MarginCm);

    public static readonly int MarginBottom =
        CmToTwips(MarginCm);

    public static readonly int MarginLeft =
        CmToTwips(MarginCm);

    public static readonly int MarginRight =
        CmToTwips(MarginCm);

    public static readonly int ContentWidth =
        PageWidth - MarginLeft - MarginRight;

    public static readonly int ContentHeight =
        PageHeight - MarginTop - MarginBottom;

    public static readonly int CellPadding =
        CmToTwips(CellPaddingCm);

    public static readonly int SectionContentHeight =
        CmToTwips(SectionContentHeightCm);

    // Columnas de la cabecera

    public static readonly int HeaderLeftWidth =
        ContentWidth / 3;

    public static readonly int HeaderCenterWidth =
        ContentWidth / 3;

    public static readonly int HeaderRightWidth =
        ContentWidth - HeaderLeftWidth - HeaderCenterWidth;

    // Dimensiones del logotipo en EMU

    public static readonly long LogoWidth =
        CmToEmu(LogoWidthCm);

    public static readonly long LogoHeight =
        CmToEmu(LogoHeightCm);

    // Columnas de participantes

    public static readonly int ParticipantNameWidth =
        CmToTwips(ParticipantNameWidthCm);

    public static readonly int ParticipantRoleWidth =
        CmToTwips(ParticipantRoleWidthCm);

    public static readonly int ParticipantRunWidth =
        CmToTwips(ParticipantRunWidthCm);

    public static readonly int ParticipantPhoneWidth =
        CmToTwips(ParticipantPhoneWidthCm);

    public static readonly int ParticipantSignatureWidth =
        ContentWidth -
        ParticipantNameWidth -
        ParticipantRoleWidth -
        ParticipantRunWidth -
        ParticipantPhoneWidth;

    public static readonly int ParticipantRowHeight =
        CmToTwips(ParticipantRowHeightCm);

    // Conversiones de unidades

    public static int CmToTwips(double centimeters)
    {
        return (int)Math.Round(
            centimeters / CentimetersPerInch * TwipsPerInch
        );
    }

    public static int MmToTwips(double millimeters)
    {
        return CmToTwips(millimeters / 10.0);
    }

    public static long CmToEmu(double centimeters)
    {
        return (long)Math.Round(
            centimeters / CentimetersPerInch * EmusPerInch
        );
    }

    public static float CmToPoints(double centimeters)
    {
        return (float)(
            centimeters / CentimetersPerInch * PointsPerInch
        );
    }
}