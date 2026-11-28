using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.API.Services;
using Samaipata.Application.Interfaces;
using Samaipata.Application.Commands;
using PortalConfigDto = Samaipata.Application.Commands.PortalConfigDto;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/config")]
[Tags("Config")]
public class ConfigController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICloudinaryService _cloudinary;
    private readonly IMapper _mapper;
    private readonly ILogger<ConfigController> _logger;

    public ConfigController(IMediator mediator, ICloudinaryService cloudinary, IMapper mapper, ILogger<ConfigController> logger)
    {
        _mediator = mediator;
        _cloudinary = cloudinary;
        _mapper = mapper;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PortalConfigDto>> GetConfig()
    {
        var dto = await _mediator.Send(new GetPortalConfigQuery());
        return Ok(dto);
    }

    [HttpPut]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<ActionResult<PortalConfigDto>> UpdateConfig([FromBody] UpdatePortalConfigDto dto)
    {
        var configDto = _mapper.Map<PortalConfigDto>(dto);
        configDto.HeroImage1Url = await ProcessHeroImage(dto.HeroImage1Url, "hero1_");
        configDto.HeroImage2Url = await ProcessHeroImage(dto.HeroImage2Url, "hero2_");
        configDto.HeroImage3Url = await ProcessHeroImage(dto.HeroImage3Url, "hero3_");

        var result = await _mediator.Send(new UpdatePortalConfigCommand(configDto));
        return Ok(result);
    }

    private async Task<string?> ProcessHeroImage(string? imageValue, string prefix)
    {
        if (imageValue == null) return null;
        if (!imageValue.StartsWith("data:image")) return imageValue;

        var base64 = imageValue[(imageValue.IndexOf(",") + 1)..];
        var bytes = Convert.FromBase64String(base64);
        using var ms = new MemoryStream(bytes);
        var (url, _) = await _cloudinary.UploadImageAsync(ms, prefix + DateTime.UtcNow.Ticks, "portal/home");
        return url;
    }
}
