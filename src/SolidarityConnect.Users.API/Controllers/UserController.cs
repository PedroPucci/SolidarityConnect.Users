using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SolidarityConnect.Users.Application.Abstractions.Persistence;
using SolidarityConnect.Users.Application.Contracts.Dto;

namespace SolidarityConnect.Users.API.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UserController : ControllerBase
    {
        private readonly IUnitOfWorkService _uow;

        public UserController(IUnitOfWorkService uow)
        {
            _uow = uow;
        }

        [AllowAnonymous]
        [HttpPost]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Add([FromBody] CreateUserRequestDto createUserRequestDto)
        {
            var result = await _uow.UserService.Add(createUserRequestDto);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [Authorize(Roles = "GestorONG")]
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(
            [FromRoute] string id,
            [FromBody] UpdateUserRequestDto updateUserRequest)
        {
            var result = await _uow.UserService.Update(id, updateUserRequest);

            if (!result.Success)
                return NotFound(result);

            return NoContent();
        }

        [Authorize(Roles = "GestorONG")]
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete([FromRoute] string id)
        {
            var result = await _uow.UserService.Delete(id);

            if (!result.Success)
                return NotFound(result);

            return NoContent();
        }

        [Authorize(Roles = "GestorONG")]
        [HttpGet("all")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get()
        {
            var result = await _uow.UserService.Get();
            return Ok(result);
        }

        [Authorize(Roles = "GestorONG")]
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById([FromRoute] string id)
        {
            var result = await _uow.UserService.GetById(id);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status501NotImplemented)]
        public IActionResult ForgotPassword()
        {
            // TODO: Implementar solicitação de recuperação de senha.

            return StatusCode(StatusCodes.Status501NotImplemented);
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status501NotImplemented)]
        public IActionResult ResetPassword()
        {
            // TODO: Implementar redefinição de senha.

            return StatusCode(StatusCodes.Status501NotImplemented);
        }
    }
}