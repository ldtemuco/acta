using ACTA.Models;

namespace ACTA.Document;

public static class ParticipantPaginator
{
    public static int GetPageCount(int participantCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(
            participantCount
        );

        return Math.Max(
            1,
            (int)Math.Ceiling(
                participantCount /
                (double)DocumentLayout.ParticipantsPerPage
            )
        );
    }

    public static List<List<Participant>> Paginate(
        IEnumerable<Participant> participants)
    {
        ArgumentNullException.ThrowIfNull(participants);

        List<List<Participant>> pages = [];

        List<Participant> currentPage = [];

        foreach (Participant participant in participants)
        {
            currentPage.Add(participant);

            if (currentPage.Count ==
                DocumentLayout.ParticipantsPerPage)
            {
                pages.Add(currentPage);

                currentPage = [];
            }
        }

        if (currentPage.Count > 0)
        {
            pages.Add(currentPage);
        }

        if (pages.Count == 0)
        {
            pages.Add([]);
        }

        return pages;
    }
}