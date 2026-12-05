/* Contact Time: the page's model. Pure functions, loadable in Node for tests (Tools/contact_model_test.js),
 * as in the Density Lab project's labs. The page (app.js) passes the room's clicks to act(), lets
 * the clock run with advance(), and scores the level at the door with score(). Nothing here
 * touches the page or the 3D room.
 *
 * Level 1 (BSL-1): the practical is over. A worktop with a dried residue and a stainless-steel
 * tray have to be decontaminated, the waste dealt with and hands washed before leaving. The
 * organism is the project's fictional "bench rod": a vegetative bacterium that makes catalase.
 *
 * Every number the rules use is in NUMBERS below, with its unit and where it comes from:
 *   CDC      = stated in CDC's Guideline for Disinfection and Sterilization in Healthcare
 *              Facilities (2008), the Chemical Disinfectants and Recommendations pages
 *   Project  = a decision made for this simulation (project brief)
 *   Modelled = a first-pass figure with no measured value behind it yet: for the
 *              microbiologists to correct
 * Kill is counted in log10 reductions and is a straight line in wet contact time (the
 * Chick-Watson rule with a concentration exponent of 1), capped at the starting load.
 */
(function (root) {
  'use strict';

  function num(value, unit, source, note) { return { value: value, unit: unit, source: source, note: note }; }

  var NUMBERS = {
    clock:            num(3,     's of screen time for 1 min of contact time', 'Project', 'The clock runs 20 times faster than a real one.'),
    startLoad:        num(6,     'log\u2081\u2080 organisms on each surface at the start', 'Modelled', 'Also the most that can be killed.'),
    passMark:         num(5,     'log\u2081\u2080 reduction needed on each surface', 'Project', 'The pass mark for bacteria in the Chemistry model.'),
    ethanol70Time:    num(10,    's wet to reach the pass mark on a clean surface', 'CDC', 'Staphylococcus aureus and Streptococcus pyogenes were killed in 10 s by 60% to 95% ethanol; Escherichia coli by 40% to 100%.'),
    ethanol95Time:    num(10,    's wet to reach the pass mark on a clean surface', 'CDC', 'Inside the same 10 s ranges. To check: should 95% be slower than 70% for the bench rod?'),
    ethanolSoil:      num(0.02,  'of its clean-surface rate through dried soil', 'Modelled', 'CDC: alcohols cannot penetrate protein-rich materials.'),
    ethanol70Dry:     num(1,     'min until a film of 70% ethanol has dried', 'Modelled', 'CDC: alcohols evaporate rapidly, which makes extended exposure hard to achieve.'),
    ethanol95Dry:     num(0.5,   'min until a film of 95% ethanol has dried', 'Modelled', 'Less water, so it leaves sooner than 70%.'),
    bleachStock:      num(52500, 'ppm available chlorine in bleach from the bottle', 'CDC', 'Household bleach is 5.25% to 6.15% sodium hypochlorite, 52,500 to 61,500 ppm; the low end is used.'),
    chlorineRate:     num(0.005, 'log\u2081\u2080 killed per ppm of chlorine per min wet', 'Modelled', 'Fitted to CDC: 100 ppm killed 10\u2076 to 10\u2077 dried bacteria in under 10 min, taken as 5 log\u2081\u2080 in 10 min.'),
    chlorineDemand:   num(1000,  'ppm of chlorine used up by the dried soil', 'Modelled', 'CDC: hypochlorites are inactivated by organic matter.'),
    steelLimit:       num(500,   'ppm of chlorine above which bleach corrodes metal', 'CDC', 'Hypochlorites are corrosive to metals in high concentrations (above 500 ppm).'),
    quatTime:         num(10,    'min wet to reach the pass mark on a clean surface', 'CDC', 'The label contact time of most hospital disinfectants. CDC also notes studies showing activity in 1 min. To check.'),
    quatSoil:         num(0.8,   'of its clean-surface rate through dried soil', 'Modelled', 'Chemistry model: quaternary ammonium compounds are little affected by soil.'),
    peroxideTime:     num(7.5,   'min wet to reach the pass mark on a clean surface', 'Modelled', 'From CDC: catalase-rich bacteria needed 30 to 60 min in 0.6% hydrogen peroxide for a 10\u2078 reduction; 60 min taken, scaled in proportion to 3%.'),
    peroxideSoil:     num(0.1,   'of its clean-surface rate through dried soil', 'Modelled', 'Chemistry model: hydrogen peroxide is rapidly inactivated by soil.'),
    waterFilmDry:     num(4,     'min until a film of a water-based agent has dried', 'Modelled', 'Reported drying times for liquid disinfectants on surfaces are 1 to 4 min; source to confirm.'),
    tooSlow:          num(10,    'min: a needed contact time longer than this counts as too weak', 'Project', 'Decides whether a short kill is put down to Strength or to Contact.')
  };
  function n(key) { return NUMBERS[key].value; }

  var SITES = ['worktop', 'tray'];
  var SITE_NAMES = { worktop: 'The worktop', tray: 'The steel tray' };
  var DISINFECTANTS = { ethanol70: true, ethanol95: true, bleach: true, quat: true, peroxide: true };
  var DILUTIONS = [1, 10, 100, 1000];        // parts of the final volume for each part of bleach

  /** The names shown for the things in the room that answer to a click. */
  var NAMES = {
    door: 'The door', tap: 'The tap', soap: 'The soap dispenser', towels: 'The paper towels', gloves: 'The box of gloves',
    worktop: 'The worktop', tray: 'The steel tray', timer: 'The timer',
    ethanol70: 'Ethanol, 70%', ethanol95: 'Ethanol, 95%', bleach: 'Bleach', cylinder: 'The measuring cylinder (to dilute the bleach)',
    quat: 'Quaternary ammonium spray', peroxide: 'Hydrogen peroxide, 3%', detergent: 'Detergent', water: 'The water bottle',
    trash: 'An ordinary rubbish bin', heatbin: 'The lab waste bin, for the autoclave'
  };

  // ---- Words and figures ---------------------------------------------------------------------

  function thousands(x) { return String(Math.round(x)).replace(/\B(?=(\d{3})+(?!\d))/g, ','); }
  function one(x) { return (Math.round(x * 10) / 10).toFixed(1); }
  /** 2.5 -> "2:30", the simulated clock in minutes and seconds. */
  function clock(minutes) {
    var total = Math.floor(minutes * 60 + 1e-6), m = Math.floor(total / 60), s = total % 60;
    return m + ':' + (s < 10 ? '0' : '') + s;
  }
  function ppm(parts) { return n('bleachStock') / parts; }
  function agentName(agent, parts) {
    switch (agent) {
      case 'ethanol70': return '70% ethanol';
      case 'ethanol95': return '95% ethanol';
      case 'quat': return 'quaternary ammonium spray';
      case 'peroxide': return '3% hydrogen peroxide';
      case 'detergent': return 'detergent';
      case 'water': return 'water';
      case 'bleach': return (parts > 1 ? 'bleach diluted 1:' + parts : 'undiluted bleach') + ' (about ' + thousands(ppm(parts)) + ' ppm chlorine)';
    }
    return agent;
  }
  function handName(hand) {
    if (!hand) return 'nothing';
    if (hand.kind === 'towel') return 'a clean paper towel';
    return agentName(hand.agent, hand.parts);
  }

  // ---- The chemistry -------------------------------------------------------------------------

  /** log\u2081\u2080 killed per minute of wet contact. */
  function rate(agent, parts, soiled) {
    var pass = n('passMark');
    switch (agent) {
      case 'ethanol70': return pass / (n('ethanol70Time') / 60) * (soiled ? n('ethanolSoil') : 1);
      case 'ethanol95': return pass / (n('ethanol95Time') / 60) * (soiled ? n('ethanolSoil') : 1);
      case 'quat': return pass / n('quatTime') * (soiled ? n('quatSoil') : 1);
      case 'peroxide': return pass / n('peroxideTime') * (soiled ? n('peroxideSoil') : 1);
      case 'bleach': return n('chlorineRate') * Math.max(0, ppm(parts) - (soiled ? n('chlorineDemand') : 0));
    }
    return 0;      // detergent and water clean and rinse: they do not kill
  }
  /** Minutes until a film put on now has dried. */
  function dryTime(agent) {
    if (agent === 'ethanol70') return n('ethanol70Dry');
    if (agent === 'ethanol95') return n('ethanol95Dry');
    return n('waterFilmDry');
  }
  /** Minutes of wet contact this agent needs on a clean surface to reach the pass mark. */
  function needed(agent, parts) { var r = rate(agent, parts, false); return r > 0 ? n('passMark') / r : Infinity; }

  // ---- The level -----------------------------------------------------------------------------

  function newSite(key, soiled, steel) {
    return { key: key, soil: soiled, steel: steel, film: null, kill: 0, killClean: 0, wetMin: 0, used: [], last: null,
             cleaned: false, unrinsedPpm: 0, maxPpm: 0, record: [] };
  }

  /** A fresh go at the level. */
  function newLevel(level) {
    return {
      level: level || 1, minutes: 0, over: false, started: false,
      hand: null,                  // what is held: { kind: 'agent' | 'towel', agent, parts }
      gloves: false, everGloved: false, glovedWork: 0, bareWork: 0,
      usedTowels: 0,               // used paper towels waiting to go in a bin
      soap: false, handsWashed: false,
      waste: { heatbin: { towels: 0, gloves: 0 }, trash: { towels: 0, gloves: 0 } },
      sites: { worktop: newSite('worktop', true, false), tray: newSite('tray', false, true) }
    };
  }

  function note(site, s, text) { site.record.push({ t: s.minutes, text: text }); }
  function done(say) { return { kind: 'done', say: say }; }
  function info(say) { return { kind: 'info', say: say }; }
  function blocked(say) { return { kind: 'blocked', say: say }; }
  /** Bench work and waste leave hands (or gloves) dirty again. */
  function touch(s) { s.handsWashed = false; s.soap = false; if (s.gloves) s.glovedWork++; else s.bareWork++; }

  /**
   * Lets `dt` simulated minutes pass: wet disinfectant kills, and films dry. Returns what
   * happened on the way, [{ type: 'dried', site }].
   */
  function advance(s, dt) {
    var events = [];
    if (s.over || !(dt > 0)) return events;
    var end = s.minutes + dt;
    SITES.forEach(function (key) {
      var site = s.sites[key], film = site.film;
      if (!film) return;
      var wet = Math.min(end, film.driesAt) - s.minutes;
      if (wet > 0 && DISINFECTANTS[film.agent]) {
        var cap = n('startLoad');
        site.kill = Math.min(cap, site.kill + rate(film.agent, film.parts, site.soil) * wet);
        site.killClean = Math.min(cap, site.killClean + rate(film.agent, film.parts, false) * wet);
        site.wetMin += wet;
      }
      if (end >= film.driesAt - 1e-9) {
        site.film = null;
        if (film.agent !== 'water') site.record.push({ t: film.driesAt, text: 'dried, after ' + one(film.driesAt - film.since) + ' min wet' });
        events.push({ type: 'dried', site: key });
      }
    });
    s.minutes = end;
    return events;
  }

  function pick(s, agent, parts) {
    if (s.hand && s.hand.kind === 'agent' && s.hand.agent === agent && (agent !== 'bleach' || s.hand.parts === parts)) {
      s.hand = null;
      return done('Back on the shelf.');
    }
    s.hand = { kind: 'agent', agent: agent, parts: parts || 1 };
    var say = 'In hand: ' + agentName(agent, parts || 1) + '.';
    if (agent === 'bleach' && (parts || 1) === 1) say += ' To dilute it, use the measuring cylinder.';
    else say += ' Click the worktop or the tray to use it there.';
    return done(say);
  }

  /** The bleach, made up in the measuring cylinder: 1 part in `parts`. */
  function dilute(s, parts) {
    if (s.over) return blocked('The level is over. Start again to have another go.');
    if (DILUTIONS.indexOf(parts) < 0) return blocked('Choose 1:10, 1:100 or 1:1000, or use the bleach undiluted.');
    s.started = true;
    s.hand = { kind: 'agent', agent: 'bleach', parts: parts };
    return done('In hand: ' + agentName('bleach', parts) + '. Click the worktop or the tray to use it there.');
  }

  function describe(s, site) {
    var name = SITE_NAMES[site.key], film = site.film;
    var say = name + ': ' + (site.soil ? 'a dried residue from the practical' : (site.cleaned ? 'cleaned' : 'used in the practical, no visible soil'));
    if (film) say += ', wet with ' + agentName(film.agent, film.parts) + ' for ' + one(s.minutes - film.since) + ' min';
    else say += ', dry';
    return info(say + '. Pick something up first, then click here to use it.');
  }

  function useOn(s, key) {
    var site = s.sites[key], name = SITE_NAMES[key].toLowerCase(), hand = s.hand;
    if (!hand) return describe(s, site);
    touch(s);
    if (hand.kind === 'towel') {
      var was = site.film;
      site.film = null; s.usedTowels++; s.hand = null;
      note(site, s, 'wiped dry with a paper towel' + (was && was.agent !== 'water' ? ', after ' + one(s.minutes - was.since) + ' min wet' : ''));
      return done('You wipe ' + name + ' dry. The used towel needs a bin.');
    }
    if (hand.agent === 'detergent') {
      site.film = null; site.soil = false; site.cleaned = true; s.usedTowels++;
      note(site, s, 'cleaned with detergent and a paper towel');
      return done('You scrub ' + name + ' with detergent and wipe it with a paper towel' + (key === 'worktop' ? ': the residue is gone' : '') + '. The used towel needs a bin.');
    }
    if (hand.agent === 'water') {
      site.film = { agent: 'water', parts: 1, since: s.minutes, driesAt: s.minutes + dryTime('water') };
      site.unrinsedPpm = 0;
      note(site, s, 'rinsed with water');
      return done('You rinse ' + name + ' with water. Anything that was on it is washed off.');
    }
    // a disinfectant
    var same = site.film && site.film.agent === hand.agent && site.film.parts === hand.parts;
    var since = same ? site.film.since : s.minutes;
    site.film = { agent: hand.agent, parts: hand.parts, since: since, driesAt: s.minutes + dryTime(hand.agent) };
    site.last = { agent: hand.agent, parts: hand.parts };
    var label = agentName(hand.agent, hand.parts);
    if (site.used.indexOf(label) < 0) site.used.push(label);
    if (hand.agent === 'bleach' && site.steel) {
      site.unrinsedPpm = Math.max(site.unrinsedPpm, ppm(hand.parts));
      site.maxPpm = Math.max(site.maxPpm, ppm(hand.parts));
    }
    note(site, s, same ? 'wetted again with ' + label : 'wetted with ' + label);
    return done(same ? 'You wet ' + name + ' again with ' + label + '. Its contact time carries on.' : 'You wet ' + name + ' with ' + label + '. Its contact time starts now.');
  }

  function bin(s, which) {
    var into = which === 'heatbin' ? 'the lab waste bin, for the autoclave' : 'an ordinary rubbish bin';
    if (s.usedTowels > 0) {
      var count = s.usedTowels;
      s.waste[which].towels += count; s.usedTowels = 0; touch(s);
      return done((count === 1 ? 'The used towel goes' : 'The ' + count + ' used towels go') + ' into ' + into + '.');
    }
    if (s.gloves) {
      s.gloves = false; s.waste[which].gloves++; s.handsWashed = false; s.soap = false;
      return done('You peel off the gloves and drop them into ' + into + '.');
    }
    return info('Nothing to put in: no used towels, and no gloves on.');
  }

  /** One click on something in the room. Returns { kind: 'done' | 'info' | 'blocked' | 'ask' | 'over', say }. */
  function act(s, item) {
    if (s.over) return blocked('The level is over. Start again to have another go.');
    s.started = true;
    switch (item) {
      case 'ethanol70': case 'ethanol95': case 'quat': case 'peroxide': case 'detergent': case 'water':
        return pick(s, item, 1);
      case 'bleach':
        return pick(s, 'bleach', 1);
      case 'cylinder':
        return { kind: 'ask', ask: 'dilution', say: 'Choose how far to dilute the bleach with water.' };
      case 'towels':
        if (s.hand && s.hand.kind === 'towel') { s.hand = null; return done('You put the clean towel back.'); }
        s.hand = { kind: 'towel' };
        return done('In hand: a clean paper towel. Click the worktop or the tray to wipe it dry.');
      case 'gloves':
        if (s.gloves) return info('You already have gloves on. They come off at the bins, once the used towels have gone in.');
        s.gloves = true; s.everGloved = true; s.handsWashed = false; s.soap = false;
        return done('Gloves on.');
      case 'worktop': case 'tray':
        return useOn(s, item);
      case 'trash': case 'heatbin':
        return bin(s, item);
      case 'soap':
        if (s.gloves) return blocked('Take the gloves off first: they go in a bin.');
        s.soap = true;
        return done('Soap on your hands. Now the tap.');
      case 'tap':
        if (s.gloves) return blocked('Take the gloves off first: they go in a bin.');
        if (!s.soap) return info('Water alone does not wash hands. Use the soap, then the tap.');
        s.soap = false; s.handsWashed = true;
        return done('You lather for 20 s, rinse and dry your hands.');
      case 'timer':
        advance(s, 1);
        return done('You let 1 min pass. The clock reads ' + clock(s.minutes) + '.');
      case 'door':
        s.over = true;
        return { kind: 'over', say: 'You leave the room. The level is scored.' };
    }
    return info('');
  }

  // ---- The score at the door -------------------------------------------------------------------

  function judgeSite(site) {
    var pass = n('passMark'), out = { key: site.key, name: SITE_NAMES[site.key], kill: site.kill, wetMin: site.wetMin, used: site.used.slice(), ok: site.kill >= pass - 1e-9, failed: null };
    var did = site.used.length ? site.used.join(', then ') : 'no disinfectant';
    out.summary = (site.cleaned ? 'Cleaned first. ' : (site.soil ? 'Not cleaned: the dried residue is still on it. ' : '')) + 'Used: ' + did + '. Wet with disinfectant for ' + one(site.wetMin) + ' min. Kill: ' + one(site.kill) + ' log\u2081\u2080 of the ' + pass + ' log\u2081\u2080 needed.';
    if (out.ok) return out;
    if (!site.last) {
      out.failed = 'spectrum';
      out.why = out.name + ': nothing that kills the bench rod was put on it. Detergent and water clean and rinse; they do not disinfect.';
    } else if (site.killClean >= pass - 1e-9) {
      out.failed = 'strength';
      out.why = out.name + ': ' + agentName(site.last.agent, site.last.parts) + ' was wet for long enough on a clean surface, but it was put onto the dried residue, which took its strength. Clean first.';
    } else if (needed(site.last.agent, site.last.parts) > n('tooSlow')) {
      out.failed = 'strength';
      out.why = out.name + ': ' + agentName(site.last.agent, site.last.parts) + ' is too weak. Even on a clean surface it would need about ' + one(needed(site.last.agent, site.last.parts)) + ' min wet.';
    } else {
      out.failed = 'contact';
      out.why = out.name + ': ' + agentName(site.last.agent, site.last.parts) + ' was wet for ' + one(site.wetMin) + ' min in all. On a clean surface it needs about ' + one(needed(site.last.agent, site.last.parts)) + ' min wet: wet the surface again before it dries.';
    }
    return out;
  }

  /**
   * The level's result: { held, damaged, passed, points, outOf, sites: [...], checks: [{ key, name, gloss, state:
   * 'pass' | 'fail' | 'skip', text }], practice: [{ key, name, ok, text }] }.
   */
  function score(s) {
    var sites = SITES.map(function (key) { return judgeSite(s.sites[key]); });
    function failedAt(check) { return sites.filter(function (x) { return x.failed === check; }); }
    function whys(list) { return list.map(function (x) { return x.why; }).join(' '); }
    var disinfected = sites.filter(function (x) { return x.failed !== 'spectrum'; });
    var passed = sites.filter(function (x) { return x.ok; });
    var checks = [];

    // Method: contaminated waste goes to heat treatment, and none of it leaves the room
    var wrong = s.waste.trash.towels + s.waste.trash.gloves, left = s.usedTowels + (s.gloves ? 1 : 0);
    var made = wrong + left + s.waste.heatbin.towels + s.waste.heatbin.gloves;
    var method = [];
    if (s.waste.trash.towels) method.push('Used towels went into the ordinary rubbish: they carry the organism and belong in the lab waste bin, for the autoclave.');
    if (s.waste.trash.gloves) method.push('Used gloves went into the ordinary rubbish: they belong in the lab waste bin, for the autoclave.');
    if (s.usedTowels) method.push('Used towels were left on the bench.');
    if (s.gloves) method.push('You left the room with your gloves still on.');
    checks.push({ key: 'method', name: 'Method', gloss: 'the right kind of treatment for each thing',
      state: wrong + left > 0 ? 'fail' : 'pass',
      text: wrong + left > 0 ? method.join(' ') : (made ? 'The used towels and gloves went into the lab waste bin, to be killed by heat in the autoclave.' : 'No contaminated waste was made.') });

    var f = failedAt('spectrum');
    checks.push({ key: 'spectrum', name: 'Spectrum', gloss: 'the agent works on this organism',
      state: f.length ? 'fail' : 'pass',
      text: f.length ? whys(f) : 'Each surface got an agent that kills vegetative bacteria such as the bench rod.' });

    f = failedAt('strength');
    checks.push({ key: 'strength', name: 'Strength', gloss: 'strong enough where it was used',
      state: f.length ? 'fail' : (disinfected.length ? 'pass' : 'skip'),
      text: f.length ? whys(f) : (disinfected.length ? 'The agents were strong enough where they were used.' : 'Not reached: no disinfectant was used.') });

    f = failedAt('contact');
    checks.push({ key: 'contact', name: 'Contact', gloss: 'wet for long enough',
      state: f.length ? 'fail' : (passed.length ? 'pass' : 'skip'),
      text: f.length ? whys(f) : (passed.length === sites.length ? 'Both surfaces stayed wet for long enough.' : (passed.length ? 'The surface that passed stayed wet for long enough.' : 'Not reached.')) });

    var tray = s.sites.tray, limit = n('steelLimit');
    var corroding = tray.unrinsedPpm > limit;
    checks.push({ key: 'damage', name: 'Damage', gloss: 'no harm to the material',
      state: corroding ? 'fail' : 'pass',
      text: corroding ? 'Bleach at about ' + thousands(tray.unrinsedPpm) + ' ppm chlorine was left on the steel tray. Above ' + limit + ' ppm it corrodes metal: rinse it off with water once the contact time is up.'
        : (tray.maxPpm > limit ? 'Bleach above ' + limit + ' ppm chlorine was used on the steel tray and rinsed off with water.' : 'Nothing that corrodes steel was left on the tray.') });

    var practice = [
      { key: 'gloves', name: 'Gloves', ok: s.glovedWork > 0 && s.bareWork === 0,
        text: s.glovedWork > 0 && s.bareWork === 0 ? 'Gloves were on for the bench work.' : (s.glovedWork + s.bareWork === 0 ? 'No bench work was done.' : 'Some of the bench work was done with bare hands.') },
      { key: 'hands', name: 'Hands', ok: s.handsWashed,
        text: s.handsWashed ? 'Hands were washed with soap as the last thing before leaving.' : 'Hands were not washed with soap after the work and the waste.' }
    ];

    var points = checks.filter(function (c) { return c.state === 'pass'; }).length + practice.filter(function (p) { return p.ok; }).length;
    // held: nothing let the organism out. damaged: the price paid in material.
    var held = passed.length === sites.length && wrong + left === 0 && s.handsWashed;
    return { held: held, damaged: corroding, passed: held && !corroding, points: points, outOf: checks.length + practice.length,
             sites: sites, checks: checks, practice: practice, minutes: s.minutes };
  }

  // ---- For the page ----------------------------------------------------------------------------

  /** What the 3D room should look like (ContactManager.RoomView). */
  function roomView(s) {
    return { level: s.level, residue: s.sites.worktop.soil, worktopWet: !!s.sites.worktop.film, trayWet: !!s.sites.tray.film };
  }

  /**
   * The procedure the page shows beside the room, as numbered steps: [{ key, name, why, done }].
   * It gives the order of the work and leaves the scored choices (which agent, how strong, how
   * long, which bin) to the student. `done` says only that the step has been carried out, not
   * that it was carried out well: that is the door's business.
   */
  function steps(s) {
    var worktop = s.sites.worktop, tray = s.sites.tray;
    var binned = s.waste.heatbin.towels + s.waste.trash.towels;
    return [
      { key: 'gloves', name: 'Put on gloves.', why: 'The box of gloves is by the sink.',
        done: s.everGloved },
      { key: 'clean', name: 'Clean the dried residue off the worktop.', why: 'Pick up a cleaning agent on the shelf, then click the worktop.',
        done: worktop.cleaned },
      { key: 'worktop', name: 'Disinfect the worktop.', why: 'Choose an agent on the shelf, then click the worktop. Bleach is diluted in the measuring cylinder. An agent works only while the surface is wet with it: wet the surface again if it dries too soon.',
        done: !!worktop.last },
      { key: 'tray', name: 'Disinfect the steel tray.', why: 'In the same way. Not every agent is kind to steel.',
        done: !!tray.last },
      { key: 'dry', name: 'Leave both surfaces dry.', why: 'When the contact time is up. The water bottle rinses a surface; a paper towel from the sink wipes it dry.',
        done: !!worktop.last && !!tray.last && !worktop.film && !tray.film },
      { key: 'towels', name: 'Put the used paper towels in a bin.', why: 'The bins are on the right. Choose the one that suits what the towels carry.',
        done: binned > 0 && s.usedTowels === 0 },
      { key: 'ungloved', name: 'Take off the gloves.', why: 'Click a bin once the towels have gone in: the gloves go into it.',
        done: s.everGloved && !s.gloves },
      { key: 'hands', name: 'Wash your hands.', why: 'Soap first, then the tap.',
        done: s.handsWashed },
      { key: 'door', name: 'Leave by the door.', why: 'The level is scored as you go out.',
        done: s.over }
    ];
  }

  /** The status the page shows while the level runs. */
  function status(s) {
    return {
      clock: clock(s.minutes),
      hand: handName(s.hand),
      gloves: s.gloves ? 'on' : 'off',
      usedTowels: s.usedTowels,
      hands: s.handsWashed ? 'washed' : (s.soap ? 'soaped' : 'not washed'),
      sites: SITES.map(function (key) {
        var site = s.sites[key], film = site.film;
        return {
          key: key, name: SITE_NAMES[key],
          now: film ? 'wet with ' + agentName(film.agent, film.parts) + ', ' + one(s.minutes - film.since) + ' min' : (site.soil ? 'dry, with the dried residue' : 'dry'),
          record: site.record.map(function (r) { return clock(r.t) + ' ' + r.text; })
        };
      })
    };
  }

  var ContactModel = {
    VERSION: '0.2.0',
    LEVELS: [1, 2, 3, 4],      // the biosafety levels the rooms stand for
    NUMBERS: NUMBERS, NAMES: NAMES, DILUTIONS: DILUTIONS,
    newLevel: newLevel, act: act, dilute: dilute, advance: advance, score: score,
    roomView: roomView, status: status, steps: steps,
    rate: rate, needed: needed, dryTime: dryTime, ppm: ppm, agentName: agentName, clock: clock
  };

  if (typeof module !== 'undefined' && module.exports) module.exports = ContactModel;
  else root.ContactModel = ContactModel;
})(typeof window !== 'undefined' ? window : this);
