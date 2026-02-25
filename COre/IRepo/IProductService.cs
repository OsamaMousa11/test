using COre.DTo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace COre.IRepo
{
    public interface IProductService
    {
        Task<IReadOnlyList<ProductToReturnDTO>> GetAllAsync();
        Task<ProductToReturnDTO?> GetByIdAsync(int id);
        Task<ProductToReturnDTO> CreateAsync(CreateProductDTO dto);
        Task<bool> DeleteAsync(int id);
    }
}
