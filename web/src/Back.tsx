import { cameFrom, tabOf, useRoute } from './route';

/** Leads to the page somebody came from. When they opened this one directly, that is `orElse` or the page's tab. */
export function Back({ orElse }: { orElse?: string }) {
  const [page] = useRoute();

  return <a href={`#/${cameFrom() ?? orElse ?? tabOf(page)}`}>‹ Back</a>;
}
