namespace ATRIA.Application.Features.MeetingNotes.Models;

// Kişinin şu an geçerli kabulü. FirstAt: toplantıdaki ilk kabulü, CurrentSince: en son kabul ettiği an (UTC).
public record NoteAcceptance(DateTime FirstAt, DateTime CurrentSince);