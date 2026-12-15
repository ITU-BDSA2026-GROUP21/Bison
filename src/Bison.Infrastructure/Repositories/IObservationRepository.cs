using Bison.Core.Models;
public interface IObservationRepository
{
    public Task<int> GetObservationCount();
    public Task<int> GetObservationCountByAuthor(string author);
    public Task<int> GetFilteredObservationCount(string? taxonId);
    public Task<Observation?> GetObservationByID(int id);
    public Task<List<Observation>> GetObservations(int page);
    // The method below assumes that Author.Name is unique. Two authors with the same name will currently share timelines.
    public Task<List<Observation>> GetObservationsByAuthor(string author, int page);
    public Task<List<Comment>> GetCommentsByObservationID(int observationId, int page);
    public Task<List<Comment>> GetCommentsByAuthor(string author, int page);
    public Task<List<Proposal>> GetProposalsByObservationID(int observationId, int page);
    public Task<List<Proposal>> GetProposalsByAuthor(string author, int page);
    public Task DeleteFullByAuthor(string author);
    public Task DeletePartialByAuthor(string author);
    public Task<List<Observation>> GetAllObservations();
    public Task<HashSet<Author>> GetObservationUpVotes(int observationId);
    public Task<HashSet<Author>> GetProposalUpVotes(int proposalId);
    public Task<int> MakeObservation(string text, Author author, string? taxonId, string? photoName = null, string? license = null);
    public Task<int> MakeComment(string text, Author author, int id);
    public Task<int> MakeProposal(string text, Author author, int id, string? taxonId);
    public Task<bool> AddUpvoteToObservation(Author author, int observationId);
    public Task<bool> AddUpvoteToProposal(Author author, int proposalId);
    public Task<bool> RemoveUpvoteFromObservation(Author author, int observationId);
    public Task<bool> RemoveUpvoteFromProposal(Author author, int proposalId);
}