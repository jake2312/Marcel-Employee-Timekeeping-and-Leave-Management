using AutoMapper;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.DTOs.Leave;
using Marcel.Application.DTOs.Timekeeping;
using Marcel.Domain.Entities;

namespace Marcel.Application.Mapping;

public class MarcelMappingProfile : Profile
{
    public MarcelMappingProfile()
    {
        CreateMap<Department, DepartmentDto>();
        CreateMap<Shift, ShiftDto>();
        CreateMap<LeaveType, LeaveTypeDto>();

        CreateMap<AttendanceSession, AttendanceSessionDto>();
        CreateMap<AttendanceDailySummary, AttendanceDailySummaryDto>();

        CreateMap<LeaveRequest, LeaveRequestDto>()
            .ForMember(dest => dest.EmployeeName, opt => opt.MapFrom(src => src.Employee != null ? src.Employee.FullName : string.Empty))
            .ForMember(dest => dest.LeaveTypeName, opt => opt.MapFrom(src => src.LeaveType != null ? src.LeaveType.Name : string.Empty));

        CreateMap<LeaveBalance, LeaveBalanceDto>()
            .ForMember(dest => dest.LeaveTypeName, opt => opt.MapFrom(src => src.LeaveType != null ? src.LeaveType.Name : string.Empty))
            .ForMember(dest => dest.RemainingDays, opt => opt.MapFrom(src => src.RemainingDays));
    }
}
