using AutoMapper;
using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Helpers
{
    public class CustomMapping : Profile
    {
        public CustomMapping()
        {
            CreateMap<UserMaster, UserDto>();
            CreateMap<UserDto, UserMaster>();
        }
    }
}