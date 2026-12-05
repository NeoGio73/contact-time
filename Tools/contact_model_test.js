/* Contact Time: tests of the page's model (Assets/WebGLTemplates/ContactTime/model.js).
 * Run from the project folder:  node Tools/contact_model_test.js
 * Each test plays a level through the same calls the page makes and checks the score at the door.
 */
'use strict';
var path = require('path');
var M = require(process.argv[2] ? path.resolve(process.argv[2]) : path.join(__dirname, '..', 'Assets', 'WebGLTemplates', 'ContactTime', 'model.js'));

var failures = 0, count = 0;
function check(name, condition, detail) {
  count++;
  if (!condition) { failures++; console.log('FAIL  ' + name + (detail ? '   ' + detail : '')); }
  else console.log('ok    ' + name);
}
function play(steps) {
  var s = M.newLevel(1);
  steps.forEach(function (step) {
    if (typeof step === 'number') M.advance(s, step);                 // minutes of waiting
    else if (step.indexOf('dilute:') === 0) M.dilute(s, +step.slice(7));
    else M.act(s, step);
  });
  return s;
}
function state(result, key) { return result.checks.filter(function (c) { return c.key === key; })[0].state; }
function site(result, key) { return result.sites.filter(function (x) { return x.key === key; })[0]; }

var finish = ['towels', 'worktop', 'water', 'tray', 'towels', 'tray', 'heatbin', 'heatbin', 'soap', 'tap', 'door'];

// 1. The storyboard's own route: gloves, clean, bleach 1:10 on both, wait, rinse the steel, bin, wash, leave.
var s = play(['gloves', 'detergent', 'worktop', 'cylinder', 'dilute:10', 'worktop', 'tray', 1].concat(finish));
var r = M.score(s);
check('ideal run holds containment and passes', r.held === true && r.passed === true, JSON.stringify(r.checks.map(function (c) { return c.key + ':' + c.state; })));
check('ideal run scores 7 of 7', r.points === 7 && r.outOf === 7, r.points + ' of ' + r.outOf);
check('ideal run kills the whole load on both surfaces', site(r, 'worktop').kill === 6 && site(r, 'tray').kill === 6);

// 2. Ethanol straight onto the dried residue: the soil takes its strength.
s = play(['gloves', 'ethanol70', 'worktop', 'tray', 1, 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('70% ethanol on the residue fails Strength', state(r, 'strength') === 'fail' && site(r, 'worktop').failed === 'strength', site(r, 'worktop').summary);
check('70% ethanol on the clean steel tray passes', site(r, 'tray').ok === true, site(r, 'tray').summary);
check('containment does not hold', r.held === false);

// 3. 70% ethanol dries in 1 min: the kill stops there however long the wait.
s = play(['gloves', 'ethanol70', 'worktop', 30]);
var kill1 = s.sites.worktop.kill, wet1 = s.sites.worktop.wetMin;
check('ethanol film dries after 1 min', s.sites.worktop.film === null && Math.abs(wet1 - 1) < 1e-9, 'wet ' + wet1 + ' min');
check('kill through soil in that minute is 0.6 log10', Math.abs(kill1 - 0.6) < 1e-9, kill1 + ' log10');
check('the room shows the worktop dry again', M.roomView(s).worktopWet === false);

// 4. Quaternary ammonium on a cleaned worktop, one wetting only: wet 4 min of the 10 min it needs.
s = play(['gloves', 'detergent', 'worktop', 'quat', 'worktop', 12, 'ethanol70', 'tray', 1, 'heatbin', 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('one wetting of quat fails Contact', state(r, 'contact') === 'fail' && site(r, 'worktop').failed === 'contact', site(r, 'worktop').summary);
check('its kill is 2.0 log10 in 4.0 min', Math.abs(site(r, 'worktop').kill - 2) < 1e-9 && Math.abs(site(r, 'worktop').wetMin - 4) < 1e-9);

// 5. The same, wetted again before it dries: 3.5 + 3.5 + 4 = 11 min wet.
s = play(['gloves', 'detergent', 'worktop', 'quat', 'worktop', 3.5, 'worktop', 3.5, 'worktop', 5, 'ethanol70', 'tray', 1, 'heatbin', 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('quat wetted again twice passes', site(r, 'worktop').ok === true && state(r, 'contact') === 'pass', site(r, 'worktop').summary);
check('and the run holds', r.held === true);

// 6. Bleach 1:10 left on the steel tray: Damage.
s = play(['gloves', 'detergent', 'worktop', 'dilute:10', 'worktop', 'tray', 2, 'heatbin', 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('bleach 1:10 left on steel fails Damage', state(r, 'damage') === 'fail');
check('though the kill itself passed on both', site(r, 'worktop').ok && site(r, 'tray').ok);
check('so the organism is contained but the level is not passed', r.held === true && r.damaged === true && r.passed === false);

// 7. Bleach 1:100 on the residue does nothing; on a cleaned worktop it passes in under 2 min.
s = play(['gloves', 'dilute:100', 'worktop', 4]);
check('bleach 1:100 on the residue kills nothing', s.sites.worktop.kill === 0);
s = play(['gloves', 'detergent', 'worktop', 'dilute:100', 'worktop', 2]);
check('bleach 1:100 on a cleaned worktop passes in 2 min', s.sites.worktop.kill >= 5, s.sites.worktop.kill + ' log10');
check('bleach 1:100 needs about 1.9 min on a clean surface', Math.abs(M.needed('bleach', 100) - 5 / (0.005 * 525)) < 1e-9, M.needed('bleach', 100) + ' min');

// 8. Bleach 1:1000 is too weak: about 19 min wet on a clean surface.
s = play(['gloves', 'detergent', 'worktop', 'dilute:1000', 'worktop', 6, 'ethanol70', 'tray', 1, 'heatbin', 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('bleach 1:1000 fails Strength as too weak', site(r, 'worktop').failed === 'strength' && /too weak/.test(site(r, 'worktop').why), site(r, 'worktop').why);

// 9. Detergent and water only: Spectrum.
s = play(['gloves', 'detergent', 'worktop', 'tray', 'water', 'worktop', 'tray', 'heatbin', 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('detergent and water alone fail Spectrum', state(r, 'spectrum') === 'fail' && state(r, 'strength') === 'skip' && state(r, 'contact') === 'skip');

// 10. Waste in the ordinary rubbish: Method.
s = play(['gloves', 'detergent', 'worktop', 'ethanol70', 'worktop', 'tray', 1, 'trash', 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('used towels in the ordinary rubbish fail Method', state(r, 'method') === 'fail' && r.held === false);
check('everything else passed', r.points === 6, r.points + ' of ' + r.outOf);

// 11. Hands: soap and tap are refused with gloves on; leaving unwashed breaks containment.
s = play(['gloves', 'detergent', 'worktop', 'ethanol70', 'worktop', 'tray', 1, 'heatbin']);
check('soap is refused with gloves on', M.act(s, 'soap').kind === 'blocked' && M.act(s, 'tap').kind === 'blocked');
M.act(s, 'heatbin'); M.act(s, 'door');
r = M.score(s);
check('leaving without washing hands does not hold', r.held === false && r.practice[1].ok === false && r.points === 6);

// 12. Bare hands on the bench are noted, and do not break containment by themselves.
s = play(['detergent', 'worktop', 'ethanol70', 'worktop', 'tray', 1, 'heatbin', 'soap', 'tap', 'door']);
r = M.score(s);
check('bare-handed bench work is noted', r.practice[0].ok === false && r.held === true && r.points === 6);

// 13. Walking straight out.
s = play(['door']);
r = M.score(s);
check('walking straight out fails Spectrum and does not hold', state(r, 'spectrum') === 'fail' && r.held === false);
check('after the door nothing more can be done', M.act(s, 'gloves').kind === 'blocked');

// 14. 3% hydrogen peroxide on the clean tray: 7.5 min wet, so one wetting (4 min) is short.
s = play(['gloves', 'peroxide', 'tray', 10]);
check('one wetting of peroxide gives 2.7 log10', Math.abs(s.sites.tray.kill - 5 / 7.5 * 4) < 1e-9, s.sites.tray.kill + ' log10');
s = play(['gloves', 'peroxide', 'tray', 3.9, 'tray', 4]);
check('wetted again it passes', s.sites.tray.kill >= 5, s.sites.tray.kill + ' log10');

// 15. The timer lets 1 min pass; the clock reads in minutes and seconds.
s = play(['timer', 'timer', 0.5]);
check('clock after two timer clicks and half a minute', M.clock(s.minutes) === '2:30', M.clock(s.minutes));

// 17. The procedure: nothing done at the start, every step done after the storyboard's route.
function doneSteps(state) { return M.steps(state).filter(function (x) { return x.done; }).map(function (x) { return x.key; }); }
check('the procedure has nine steps, none done at the start', M.steps(M.newLevel(1)).length === 9 && doneSteps(M.newLevel(1)).length === 0);
s = play(['gloves', 'detergent', 'worktop', 'dilute:10', 'worktop']);
check('steps tick as they are done, in any order', doneSteps(s).join(' ') === 'gloves clean worktop', doneSteps(s).join(' '));
s = play(['gloves', 'detergent', 'worktop', 'cylinder', 'dilute:10', 'worktop', 'tray', 1].concat(finish));
check('all nine steps are done after the storyboard route', doneSteps(s).length === 9, doneSteps(s).join(' '));
s = play(['ethanol70', 'worktop', 'tray', 2]);
check('a film that dries by itself counts as dry; no gloves leaves steps 1 and 7 open', doneSteps(s).join(' ') === 'worktop tray dry', doneSteps(s).join(' '));

// 16. Every number in the table has a unit and a source.
var bad = Object.keys(M.NUMBERS).filter(function (k) { var x = M.NUMBERS[k]; return typeof x.value !== 'number' || !x.unit || ['CDC', 'Project', 'Modelled'].indexOf(x.source) < 0 || !x.note; });
check('every number has a value, a unit, a source and a note', bad.length === 0, bad.join(', '));

console.log('\n' + (count - failures) + ' of ' + count + ' checks passed');
process.exit(failures ? 1 : 0);
