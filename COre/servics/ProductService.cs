using AutoMapper;
using COre.Domain.Entite;
using COre.DTo;
using COre.IRepo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace infra
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public ProductService(IUnitOfWork unitOfWork,
                              IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<ProductToReturnDTO>> GetAllAsync()
        {
            var products = await _unitOfWork
                .Repository<Product>()
                .GetAllAsync(p => p.Category);

            return _mapper.Map<IReadOnlyList<ProductToReturnDTO>>(products);
        }

        public async Task<ProductToReturnDTO?> GetByIdAsync(int id)
        {
            var product = await _unitOfWork
                .Repository<Product>()
                .GetByIdAsync(id, p => p.Category);

            if (product == null)
                return null;

            return _mapper.Map<ProductToReturnDTO>(product);
        }

        public async Task<ProductToReturnDTO> CreateAsync(CreateProductDTO dto)
        {
            var product = _mapper.Map<Product>(dto);

            await _unitOfWork.Repository<Product>()
                             .AddAsync(product);

            await _unitOfWork.CompleteAsync();

            var created = await _unitOfWork
                .Repository<Product>()
                .GetByIdAsync(product.Id, p => p.Category);

            return _mapper.Map<ProductToReturnDTO>(created);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var product = await _unitOfWork
                .Repository<Product>()
                .GetByIdAsync(id);

            if (product == null)
                return false;

            _unitOfWork.Repository<Product>()
                       .Delete(product);

            await _unitOfWork.CompleteAsync();

            return true;
        }
    }
}
