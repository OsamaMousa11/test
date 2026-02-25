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
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public CategoryService(IUnitOfWork unitOfWork,
                               IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IReadOnlyList<CategoryDTO>> GetAllAsync()
        {
            var categories = await _unitOfWork
                .Repository<Category>()
                .GetAllAsync();

            return _mapper.Map<IReadOnlyList<CategoryDTO>>(categories);
        }

        public async Task<CategoryDTO?> GetByIdAsync(int id)
        {
            var category = await _unitOfWork
                .Repository<Category>()
                .GetByIdAsync(id);

            if (category == null)
                return null;

            return _mapper.Map<CategoryDTO>(category);
        }

        public async Task<CategoryDTO> CreateAsync(CategoryDTO dto)
        {
            var category = _mapper.Map<Category>(dto);

            await _unitOfWork
                .Repository<Category>()
                .AddAsync(category);

            await _unitOfWork.CompleteAsync();

            return _mapper.Map<CategoryDTO>(category);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var category = await _unitOfWork
                .Repository<Category>()
                .GetByIdAsync(id);

            if (category == null)
                return false;

            _unitOfWork.Repository<Category>()
                       .Delete(category);

            await _unitOfWork.CompleteAsync();

            return true;
        }
    }
}
