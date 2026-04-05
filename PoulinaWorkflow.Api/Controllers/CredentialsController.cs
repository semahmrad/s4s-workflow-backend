using Microsoft.AspNetCore.Mvc;
using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;

namespace PoulinaWorkflow.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CredentialsController : ControllerBase
    {
        private readonly ICredentialService _credentialService;

        public CredentialsController(ICredentialService credentialService)
        {
            _credentialService = credentialService;
        }

        [HttpGet]
        public async Task<ActionResult<List<CredentialDto>>> GetCredentials()
        {
            var items = await _credentialService.GetAllAsync();
            return Ok(items);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CredentialDto>> GetCredential(Guid id)
        {
            var dto = await _credentialService.GetByIdAsync(id);
            if (dto == null) return NotFound();
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<CredentialDto>> Create(CreateCredentialRequest request)
        {
            var dto = await _credentialService.CreateAsync(request);
            return CreatedAtAction(nameof(GetCredential), new { id = dto.Id }, dto);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<CredentialDto>> Update(Guid id, UpdateCredentialRequest request)
        {
            var dto = await _credentialService.UpdateAsync(id, request);
            if (dto == null) return NotFound();
            return Ok(dto);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _credentialService.DeleteAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }
    }
}
