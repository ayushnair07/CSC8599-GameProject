using System.Collections.Generic;

public static class QuestCatalog
{
    public static List<QuestDefinition> CreateAll()
    {
        return new List<QuestDefinition>
        {
            Q("campus_kings_gate", "King's Gate", 54.9796f, -1.6158f, 40f,
                "Main entrance and Student Services hub of Newcastle University.",
                "Start here to find Student Services, ID cards, and campus support — a useful first stop for new arrivals."),

            Q("campus_armstrong", "Armstrong Building", 54.9791f, -1.6148f, 40f,
                "One of Newcastle University's oldest and most iconic buildings.",
                "A landmark of campus history and architecture — great for photos and learning about the university's roots."),

            Q("campus_philip_robinson", "Philip Robinson Library", 54.9794f, -1.6140f, 40f,
                "The university's largest library and study space.",
                "Explore the main library early so you know where to study, borrow books, and find quiet workspaces."),

            Q("campus_students_union", "Newcastle University Students' Union", 54.9802f, -1.6164f, 40f,
                "Home to student societies, events and student support.",
                "Join societies, find events, and meet other students — the SU is the social heart of campus life."),

            Q("campus_sports_centre", "Newcastle University Sports Centre", 54.9788f, -1.6187f, 40f,
                "University gym and sports facilities.",
                "Discover gyms, classes, and sports clubs to stay active and meet people outside your course."),

            Q("museum_hancock", "Great North Museum: Hancock", 54.9803f, -1.6136f, 40f,
                "Free museum beside the university campus.",
                "A free museum next to campus with natural history and world cultures — ideal for a short cultural break."),

            Q("transport_haymarket", "Haymarket Metro Station", 54.9788f, -1.6131f, 40f,
                "Main Metro station serving the university area.",
                "Learn the Metro early — Haymarket connects you across Newcastle and beyond for everyday travel."),

            Q("landmark_monument", "Grey's Monument", 54.9738f, -1.6130f, 40f,
                "Iconic landmark in Newcastle city centre.",
                "A classic meeting point in the city centre and a symbol of Newcastle's civic history."),

            Q("shopping_northumberland", "Northumberland Street", 54.9735f, -1.6120f, 40f,
                "Main shopping street in Newcastle.",
                "The city's main high street for shopping, essentials, and getting familiar with central Newcastle."),

            Q("shopping_eldon_square", "Eldon Square", 54.9742f, -1.6137f, 40f,
                "Major shopping centre in the city centre.",
                "Find shops, food courts, and covered walkways — useful in any weather for errands and exploring."),

            Q("market_grainger", "Grainger Market", 54.9725f, -1.6172f, 40f,
                "Historic indoor market with local food and shops.",
                "Try local food stalls and independent traders in one of Newcastle's historic indoor markets."),

            Q("station_central", "Newcastle Central Station", 54.9684f, -1.6174f, 40f,
                "Main railway station for national travel.",
                "Know your main rail hub for trips home, weekends away, and arriving into the city."),

            Q("castle_newcastle", "Newcastle Castle", 54.9680f, -1.6108f, 45f,
                "Historic castle that gave the city its name.",
                "Visit the castle that named the city — a short history lesson with great views over the Tyne."),

            Q("cathedral_newcastle", "Newcastle Cathedral", 54.9702f, -1.6089f, 40f,
                "Historic cathedral in the city centre.",
                "A peaceful historic church in the city centre — worth seeing for architecture and quiet reflection."),

            Q("museum_discovery", "Discovery Museum", 54.9712f, -1.6275f, 40f,
                "Free museum covering science and local history.",
                "Free science and local history exhibits — a great rainy-day discovery near the city centre."),

            Q("centre_for_life", "Life Science Centre", 54.9693f, -1.6234f, 40f,
                "Interactive science centre.",
                "Hands-on science experiences close to Central Station — fun for curious explorers of any subject."),

            Q("quayside", "Newcastle Quayside", 54.9696f, -1.6028f, 45f,
                "Riverside area with restaurants and scenic walks.",
                "Walk the riverside for food, views, and a classic Newcastle evening atmosphere."),

            Q("tyne_bridge", "Tyne Bridge Viewpoint", 54.9692f, -1.6035f, 45f,
                "Famous viewpoint of the Tyne Bridge.",
                "Capture one of the UK's most recognisable bridges — a must-see photo stop for new students."),

            Q("millennium_bridge", "Gateshead Millennium Bridge", 54.9681f, -1.6016f, 45f,
                "Iconic tilting bridge across the River Tyne.",
                "Cross (or watch) the famous tilting bridge linking Newcastle and Gateshead along the Quayside."),

            Q("st_james_park", "St James' Park", 54.9756f, -1.6217f, 45f,
                "Home stadium of Newcastle United FC.",
                "See the home of the Magpies — a huge part of local culture even if you are not a football fan."),

            Q("exhibition_park", "Exhibition Park", 54.9830f, -1.6204f, 40f,
                "Large public park near campus.",
                "A green space near campus for walks, fresh air, and a break from lectures."),

            Q("leazes_park", "Leazes Park", 54.9775f, -1.6252f, 40f,
                "Historic public park close to the university.",
                "One of Newcastle's oldest parks — ideal for relaxing between campus and the city."),

            Q("ouseburn", "Ouseburn Valley", 54.9748f, -1.5937f, 45f,
                "Creative district with cafés, art and music venues.",
                "Explore Newcastle's creative quarter for cafés, art, music, and a different side of student life.")
        };
    }

    static QuestDefinition Q(string id, string name, float lat, float lng, float radius, string description, string why)
    {
        return new QuestDefinition
        {
            id = id,
            displayName = name,
            latitude = lat,
            longitude = lng,
            triggerRadiusMetres = radius,
            shortDescription = description,
            whyVisit = why
        };
    }
}
