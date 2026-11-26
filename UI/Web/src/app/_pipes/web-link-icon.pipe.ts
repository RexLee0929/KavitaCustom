import {Pipe, PipeTransform} from '@angular/core';

/**
 * Manga Custom fork: maps a web link URL to a locally bundled site icon, so the
 * site logo renders even when the server-side favicon fetch fails (e.g. sites
 * behind bot protection like AniList/bgm.tv).
 * Returns null when there is no bundled icon — callers fall back to the server favicon endpoint.
 */
/**
 * Manga Custom fork: sorts web links so that links from the same site are grouped
 * together (order of first appearance determines group order; order within a group preserved).
 */
export function groupWebLinks(links: Array<string> | null | undefined): Array<string> {
  if (!links || links.length === 0) return [];
  const domainOf = (u: string): string => {
    try {
      return new URL(u).hostname.toLowerCase().replace(/^www\./, '');
    } catch {
      return u;
    }
  };
  const groupOrder = new Map<string, number>();
  const result: Array<string> = [];
  for (const link of links) {
    const domain = domainOf(link);
    if (!groupOrder.has(domain)) {
      groupOrder.set(domain, groupOrder.size);
    }
  }
  return [...links].sort((a, b) => groupOrder.get(domainOf(a))! - groupOrder.get(domainOf(b))!);
}

@Pipe({
  name: 'webLinkIcon',
  standalone: true
})
export class WebLinkIconPipe implements PipeTransform {

  transform(url: string | null | undefined): string | null {
    if (!url) return null;
    const u = url.toLowerCase();

    if (u.includes('anilist.co')) return 'assets/images/ExternalServices/AniList.png';
    if (u.includes('myanimelist.net')) return 'assets/images/ExternalServices/MAL.png';
    if (u.includes('mangabaka.org')) return 'assets/images/ExternalServices/mangabaka.png';
    if (u.includes('bgm.tv') || u.includes('bangumi.tv')) return 'assets/images/ExternalServices/bgm.png';
    if (u.includes('hardcover.app')) return 'assets/images/ExternalServices/hardcover.png';
    if (u.includes('comicbookroundup.com')) return 'assets/images/ExternalServices/ComicBookRoundup.png';
    if (u.includes('books.google.com')) return 'assets/images/ExternalServices/GoogleBooks.png';
    if (u.includes('openlibrary.org')) return 'assets/images/ExternalServices/OpenLibrary.png';

    return null;
  }
}
