
using Sakan.BLL.ModelVM.Hosting;

namespace Sakan.BLL.Service.Abstraction
{
 
    public interface IHostPropertyService
    {
        (bool Success, string Message, HostPropertyListVM? Data) GetList(string hostId, int page);
        (bool Success, string Message, HostPropertyDetailsVM? Data) GetDetails(int id, string hostId);
        (bool Success, string Message, HostPropertyFormVM? Data) GetForCreate();
        (bool Success, string Message, HostPropertyFormVM? Data) GetForEdit(int id, string hostId);
        void FillOptions(HostPropertyFormVM model, string hostId); 
        (bool Success, string Message, int Data) Create(HostPropertyFormVM model, string hostId);
        (bool Success, string Message) Update(HostPropertyFormVM model, string hostId);
        (bool Success, string Message) SetActive(int id, bool isActive, string hostId);
    }
} 
