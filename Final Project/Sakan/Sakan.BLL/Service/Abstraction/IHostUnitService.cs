
using Sakan.BLL.ModelVM.Hosting;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IHostUnitService
    {
        (bool Success, string Message, HostUnitFormVM? Data) GetForCreate(int propertyId, string hostId);
        (bool Success, string Message, HostUnitFormVM? Data) GetForEdit(int unitId, string hostId);
        void FillOptions(HostUnitFormVM model, string hostId); 
        (bool Success, string Message, int Data) Create(HostUnitFormVM model, string hostId);
        (bool Success, string Message) Update(HostUnitFormVM model, string hostId);
        (bool Success, string Message) SetActive(int unitId, bool isActive, string hostId);
    }
}

