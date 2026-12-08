namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Queries
{
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.ReadModels;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts;

    // TODO: This query is part of other bounded context (Administration)
    public sealed record class GetUsersQuery(
        int PageNumber,
        int PageSize)
            : IPaginatedQuery, IQuery<PaginatedCollectionOutputDto<UserReadModel>>;
}