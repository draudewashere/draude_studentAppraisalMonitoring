using Microsoft.AspNetCore.Mvc;

namespace StudentAppraisalMonitoring.Controllers;

public class AppraisalController : Controller
{
    private readonly AppraisalService _service;
    public AppraisalController(AppraisalService service) => _service = service;

    public async Task<IActionResult> Index() => View(await _service.AppraiseAllAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Run()
    {
        await _service.RunAndSaveAsync();
        TempData["Message"] = "Appraisal complete. Student statuses were updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _service.AppraiseAsync(id);
        return result == null ? NotFound() : View(result);
    }
}