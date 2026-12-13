export interface MonthlyPriceQuantityResponse {
  itemId: number;
  priceQuantityResponses: PriceQuantityResponse[];
}

export interface PriceQuantityResponse {
  fetchedAtUtc: string | null;
  lowestUnitPrice: number | null;
  totalQuantityPosted: number | null;
}
