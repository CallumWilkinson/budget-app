import { cameFrom } from './route';

/** Leads to the page somebody came from, whichever that was. */
export function Back() {
  return <a href={`#/${cameFrom()}`}>‹ Back</a>;
}
