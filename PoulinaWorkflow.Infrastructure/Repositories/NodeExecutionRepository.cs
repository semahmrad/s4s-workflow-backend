using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;

namespace PoulinaWorkflow.Infrastructure.Repositories
{
    public class NodeExecutionRepository : INodeExecutionRepository
    {
        private readonly AppDbContext _context;

        public NodeExecutionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<NodeExecution> AddAsync(NodeExecution nodeExecution)
        {
            _context.NodeExecutions.Add(nodeExecution);
            await _context.SaveChangesAsync();
            return nodeExecution;
        }

        public async Task UpdateAsync(NodeExecution nodeExecution)
        {
            _context.NodeExecutions.Update(nodeExecution);
            await _context.SaveChangesAsync();
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
