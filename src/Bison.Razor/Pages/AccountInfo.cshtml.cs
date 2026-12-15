using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Bison.Core.Models;
using Microsoft.EntityFrameworkCore.Internal;

namespace Bison.Razor.Pages;

[Authorize]
public class AccountInfoModel : PageModel
{

    private readonly IObservationService _observationService;
    private readonly UserManager<Author> _userManager;
    public List<ReadObservationDTO> Observations { get; set; } = new();
    public List<ReadCommentDTO> Comments { get; set; } = new();
    public List<ReadProposalDTO> Proposals { get; set; } = new();
    public Author Author { get; set; }
    private readonly SignInManager<Author> _signInManager;

    [BindProperty]
    public bool? UserResponse { get; set; }

    //    public void OnGet(bool? response)
    //    {
    //        UserResponse = response;
    //    }

    public async Task<IActionResult> OnPostConfirmAsync(bool answer)
    {

        await ForgetMe(answer);

        await _signInManager.SignOutAsync();

        return Redirect("/obs");

    }

    public AccountInfoModel(IObservationService observationService, UserManager<Author> userManager, SignInManager<Author> signInManager)
    {
        _observationService = observationService;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<IActionResult> OnGetAsync(int page = 1, bool? response = null)
    {

        UserResponse = response;

        Author = await _userManager.GetUserAsync(User);

        string author = Author.UserName;

        Observations = await _observationService.GetObservationsByAuthor(author, page);
        Comments = await _observationService.GetCommentsByAuthor(author, page);
        Proposals = await _observationService.GetProposalsByAuthor(author, page);
        return Page();
    }

    public async Task ForgetMe(bool? fullDelete)
    {
        Author = await _userManager.GetUserAsync(User);
        string author = Author.UserName;
        if (fullDelete.HasValue && fullDelete.Value)
        {
            await _observationService.DeleteFullByAuthor(author);
        }
        else if (fullDelete.HasValue && !fullDelete.Value)
        {
            await _observationService.DeletePartialByAuthor(author);
        }

    }
}
