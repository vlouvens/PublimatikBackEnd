using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Core.Application.Mappings;

/// <summary>
/// Profil AutoMapper pour le mapping des entités liées au calendrier
/// </summary>
//public class CalendarProfile : Profile
//{
//    public CalendarProfile()
//    {
//        // Mapping de Post à CalendarPostDto
//        _ = CreateMap<Post, CalendarPostDto>()
//            .ForMember(dest => dest.Channel, opt => opt.MapFrom(src => src.SocialMediaAccount.Platform))
//            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));

//        // D'autres mappings liés au calendrier peuvent être ajoutés ici
//    }
//}