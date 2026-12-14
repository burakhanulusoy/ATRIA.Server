using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Mappings;
using ATRIA.Domain.Enums;
using AutoMapper;

namespace ATRIA.Application.Features.Messaging;

public class MessagingProfile : Profile
{
    private const int ReplyPreviewLength = 100;

    public MessagingProfile()
    {
        CreateMap<MessageSenderRow, MessageSenderResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));

        // Silinmiş mesajın metni hiç gönderilmez
        CreateMap<MessageRow, MessageResult>()
            .ForMember(d => d.Content, o => o.MapFrom(s => s.IsRemoved ? null : s.Content));

        CreateMap<ReplyPreviewRow, ReplyPreviewResult>()
            .ForMember(d => d.Preview, o => o.MapFrom(s => s.IsRemoved ? null : Shorten(s.Content)));

        CreateMap<MessageCallRow, MessageCallResult>();

        // Özel sohbetin karşı tarafı. Status (canlı durum) handler'da hesaplanır.
        CreateMap<UserCardRow, DirectPartnerResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath))
            .ForMember(d => d.IsAccountClosed, o => o.MapFrom(s => s.Status == AccountStatus.Closed))
            .ForMember(d => d.Status, o => o.Ignore());

        // Üye satırı -> ekran sonucu. Fotoğraf yolu imzalı adrese çevrilir; durum handler'da hesaplanır.
        CreateMap<ConversationMemberRow, ConversationMemberResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath))
            .ForMember(d => d.Status, o => o.Ignore());

    }

    private static string Shorten(string text)
    {
        if (text.Length <= ReplyPreviewLength)
        {
            return text;
        }

        return text[..ReplyPreviewLength] + "…";
    }



}