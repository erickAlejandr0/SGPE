using Microsoft.AspNetCore.Mvc;
using Sgpe.Api.Extensions;

namespace Sgpe.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected int PsicologoId => User.PsicologoId();
}
