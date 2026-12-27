/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;

namespace Match;

// What to send once the map ends. The events are created along with the result, as the next map may
// be loaded by then, and the game's scores and sides are reset.
public class MapEndResult
{
    public required MapResultEvent MapResultEvent { get; init; }

    // Null if another map follows.
    public required SeriesEndEvent? SeriesEndEvent { get; init; }

    public bool IsSeriesOver => SeriesEndEvent != null;
}
